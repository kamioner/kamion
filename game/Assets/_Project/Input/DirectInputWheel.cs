#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Runtime.InteropServices;
using P = System.IntPtr;

namespace Game.Controls
{
    // DirectInput 8W. All calls, including teardown, on the Unity main thread.
    // COM slots include IUnknown. Blittable parameters and cached delegates in the fixed step.
    internal sealed class DirectInputWheel : IForceFeedbackSink, IDisposable
    {
        [DllImport("dinput8.dll")] static extern int DirectInput8Create(P module, int version, ref Guid iid, out P api, P outer);
        [DllImport("kernel32.dll")] static extern P GetModuleHandle(string name);
        [DllImport("user32.dll")] static extern P GetActiveWindow();
        delegate int Visit(P instance, P context);
        delegate int Enumerate(P api, int type, Visit callback, P context, int flags);
        delegate int Create(P api, ref Guid guid, out P device, P outer);
        delegate int Simple(P self);
        delegate int Coop(P device, P window, int flags);
        delegate int Format(P device, ref DataFormat format);
        delegate int Property(P device, P key, ref Dword value);
        delegate int CreateEffect(P device, ref Guid type, ref Effect parameters, out P effect, P outer);
        delegate int Set(P effect, ref Effect parameters, int flags);
        delegate int Start(P effect, int iterations, int flags);

        [StructLayout(LayoutKind.Sequential)]
        struct DataFormat { public int size, objectSize, flags, bytes, count; public P objects; }
        [StructLayout(LayoutKind.Sequential)]
        struct ObjectFormat { public P guid; public int offset, type, flags; }
        [StructLayout(LayoutKind.Sequential)]
        struct Dword { public int size, header, obj, how, value; }
        [StructLayout(LayoutKind.Sequential)]
        struct Effect
        {
            public int size, flags, duration, period, gain, trigger, repeat, count;
            public P axes, direction, envelope;
            public int bytes;
            public P data;
            public int delay;
        }

        static T Method<T>(P self, int slot) where T : Delegate =>
            Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(self), slot * P.Size));

        sealed class Match { public int product, count; public Guid instance; }
        [AOT.MonoPInvokeCallback(typeof(Visit))]
        static int MatchDevice(P instance, P context)
        {
            var match = (Match)GCHandle.FromIntPtr(context).Target;
            // DIDEVICEINSTANCEW: dwSize, guidInstance, guidProduct (Data1 = PID:VID).
            if (Marshal.ReadInt32(instance, 20) == match.product)
            {
                match.instance = Marshal.PtrToStructure<Guid>(P.Add(instance, 4));
                match.count++;
            }
            return 1;
        }

        P api, device, memory;
        readonly P[] effects = new P[4];
        readonly Effect[] parameters = new Effect[4];
        readonly Set[] setters = new Set[4];
        readonly Start[] starts = new Start[4];
        readonly Simple[] stops = new Simple[4];
        readonly bool[] playing = new bool[4];
        bool acquired, restoreCentre;
        Dword centre;
        public bool Available { get; private set; }

        public bool Open(int product)
        {
            var hwnd = GetActiveWindow();
            var iid = new Guid("bf798031-483a-4da2-aa99-5d64ed369700");
            if (hwnd == P.Zero || DirectInput8Create(GetModuleHandle(null), 0x800, ref iid, out api, P.Zero) < 0) return false;
            var match = new Match { product = product };
            var handle = GCHandle.Alloc(match);
            try
            {
                // DI8DEVCLASS_GAMECTRL, attached and force feedback capable.
                if (Method<Enumerate>(api, 4)(api, 4, MatchDevice, GCHandle.ToIntPtr(handle), 0x101) < 0 || match.count != 1) return false;
            }
            finally { handle.Free(); }
            if (Method<Create>(api, 3)(api, ref match.instance, out device, P.Zero) < 0) return false;
            memory = Marshal.AllocHGlobal(160);
            for (int i = 0; i < 160; i += 4) Marshal.WriteInt32(memory, i, 0);
            Marshal.StructureToPtr(new Guid("a36d02e0-c9f3-11cf-bfc7-444553540000"), memory, false);
            var axis = new ObjectFormat { guid = memory, type = 0xffff03 };
            var format = new DataFormat { size = Marshal.SizeOf<DataFormat>(), objectSize = Marshal.SizeOf<ObjectFormat>(),
                flags = 1, bytes = 4, count = 1, objects = P.Add(memory, 16) };
            Marshal.StructureToPtr(axis, format.objects, false);
            if (Method<Format>(device, 11)(device, ref format) < 0 ||
                Method<Coop>(device, 13)(device, hwnd, 5) < 0) return false; // exclusive foreground
            centre = new Dword { size = 20, header = 16 };
            if (Method<Property>(device, 5)(device, new P(9), ref centre) >= 0 && centre.value != 0)
            {
                var off = centre;
                off.value = 0;
                restoreCentre = Method<Property>(device, 6)(device, new P(9), ref off) >= 0;
            }
            if (Method<Simple>(device, 7)(device) < 0) return false;
            acquired = true;
            Marshal.WriteInt32(memory, 44, 10000);
            // Constant, spring, damper, sine. Only the constant plays during simulation.
            int[] types = { 0x13541c20, 0x13541c27, 0x13541c28, 0x13541c23 };
            for (int i = 0; i < types.Length; i++)
            {
                var type = new Guid(types[i], unchecked((short)0x8e33), 0x11d0, 0x9a, 0xd0, 0, 0xa0, 0xc9, 0xa0, 0x6e, 0x35);
                parameters[i] = new Effect { size = Marshal.SizeOf<Effect>(), flags = 0x12, duration = -1,
                    gain = 10000, trigger = -1, count = 1, axes = P.Add(memory, 40), direction = P.Add(memory, 44),
                    bytes = i == 0 ? 4 : i == 3 ? 16 : 24, data = P.Add(memory, 48 + 24 * i) };
                if (i == 3) Marshal.WriteInt32(parameters[i].data, 12, 50000);
                if (Method<CreateEffect>(device, 18)(device, ref type, ref parameters[i], out effects[i], P.Zero) < 0)
                {
                    if (i == 0) return false;
                    continue;
                }
                setters[i] = Method<Set>(effects[i], 6);
                starts[i] = Method<Start>(effects[i], 7);
                stops[i] = Method<Simple>(effects[i], 8);
            }
            return Available = true;
        }

        public void SetConstantForce(float normalized) => Write(0, normalized);
        internal void Write(int index, float value, int periodUs = 50000)
        {
            if (!Available || setters[index] == null) return;
            int units = float.IsFinite(value) ? (int)(Math.Clamp(value, -1f, 1f) * 10000) : 0;
            var data = parameters[index].data;
            if (index == 0) Marshal.WriteInt32(data, units);
            else if (index == 3)
            {
                Marshal.WriteInt32(data, Math.Abs(units));
                Marshal.WriteInt32(data, 12, Math.Max(1, periodUs));
            }
            else
            {
                Marshal.WriteInt32(data, 4, units);
                Marshal.WriteInt32(data, 8, units);
                Marshal.WriteInt32(data, 12, 10000);
                Marshal.WriteInt32(data, 16, 10000);
            }
            // DIEP_TYPESPECIFICPARAMS | DIEP_NORESTART
            if (setters[index](effects[index], ref parameters[index], 0x40000100) < 0 ||
                (!playing[index] && starts[index](effects[index], 1, 0) < 0))
            {
                Available = false;
                Dispose();
                return;
            }
            playing[index] = true;
        }

        public void Stop()
        {
            for (int i = 0; i < effects.Length; i++)
            {
                if (playing[i] && stops[i](effects[i]) < 0) Available = false;
                playing[i] = false;
            }
        }

        static void Release(ref P ptr)
        {
            if (ptr != P.Zero) Method<Simple>(ptr, 2)(ptr);
            ptr = P.Zero;
        }

        public void Dispose()
        {
            Available = false;
            Stop();
            for (int i = 0; i < effects.Length; i++) Release(ref effects[i]);
            if (acquired) Method<Simple>(device, 8)(device);
            if (restoreCentre) Method<Property>(device, 6)(device, new P(9), ref centre);
            acquired = restoreCentre = false;
            Release(ref device);
            Release(ref api);
            if (memory != P.Zero) Marshal.FreeHGlobal(memory);
            memory = P.Zero;
        }
    }
}
#endif
