#if UNITY_EDITOR
using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using Hid = UnityEngine.InputSystem.HID.HID;

namespace Game.Controls
{
    // Tests have no Input System assembly reference. Simulated descriptor, not a USB capture.
    public sealed class SyntheticWheel : IDisposable
    {
        readonly InputDevice device;
        struct Report : IInputStateTypeInfo
        {
            public FourCC format => new FourCC('H', 'I', 'D');
            public byte x, y, rz, slider;
            public uint buttons;
        }

        public SyntheticWheel(int pid, bool raw = false)
        {
            var elements = new Hid.HIDElementDescriptor[23];
            int[] axes = { 0x30, 0x31, 0x35, raw ? 0x32 : 0x36 };
            for (int i = 0; i < elements.Length; i++)
                elements[i] = new Hid.HIDElementDescriptor
                {
                    usagePage = (Hid.UsagePage)(i < 4 ? 1 : 9), usage = i < 4 ? axes[i] : i - 3,
                    reportType = Hid.HIDReportType.Input, flags = Hid.HIDElementFlags.Variable,
                    reportSizeInBits = i < 4 ? 8 : 1, reportOffsetInBits = i < 4 ? i * 8 : 32 + i - 4,
                    logicalMax = i < 4 ? 255 : 1
                };
            var descriptor = new Hid.HIDDeviceDescriptor
            {
                vendorId = 0x046d, productId = pid, usagePage = (Hid.UsagePage)1, usage = 4,
                inputReportSize = 8, elements = elements
            };
            device = InputSystem.AddDevice(new InputDeviceDescription
            {
                interfaceName = "HID", product = "LabWheel" + pid + (raw ? "Z" : "Slider"), capabilities = descriptor.ToJson()
            });
        }

        public void Send(byte x, byte gas, byte brake, byte clutch, uint buttons = 0)
        {
            InputSystem.QueueStateEvent(device, new Report { x = x, y = gas, rz = brake, slider = clutch, buttons = buttons });
            InputSystem.Update();
        }

        public void Dispose() => InputSystem.RemoveDevice(device);
    }
}
#endif
