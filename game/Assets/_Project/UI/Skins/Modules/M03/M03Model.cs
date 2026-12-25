using System;
using Game.Controls;
using Game.Core.Settings;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.UI.Skins.M03
{
    // Host owns pending settings, driving actions and device lifetime.
    public sealed class M03Model : IDisposable
    {
        public PcVolumeSettings Audio;
        public ControlSettings Camera;
        public InputBindingsStore Bindings;
        public DrivingActions Actions;
        public HidWheelDriverInput Wheel;
        public Func<bool> Parked;
        public Action AudioChanged, ControlsChanged, BindingsChanged;
        public event Action Changed;

        public bool Pad { get; private set; }
        public bool Listening => operation != null;
        public bool PadPresent => Gamepad.current != null && Gamepad.current.enabled;
        public string Message { get; private set; } = "";
        public string Conflict { get; private set; } = "";
        public string Sample { get; private set; } = "";
        public int Index { get; private set; }
        float previousMaster = 1f;
        InputActionRebindingExtensions.RebindingOperation operation;

        public void Mix(bool gps, float ui, float engine, float ambient)
        {
            if (Audio == null) return;
            Audio.gpsVoice = gps;
            Audio.ui = Mathf.Clamp01(ui);
            Audio.engine = Mathf.Clamp01(engine);
            Audio.ambient = Mathf.Clamp01(ambient);
            AudioChanged?.Invoke();
        }

        public void Mute()
        {
            if (Audio == null) return;
            if (Audio.master > 0) { previousMaster = Audio.master; Audio.master = 0; }
            else Audio.master = previousMaster;
            AudioChanged?.Invoke();
            Changed?.Invoke();
        }

        public void Tune(float look, float exponent)
        {
            if (Camera == null && Bindings == null) return;
            if (Camera != null) Camera.lookSensitivity = Mathf.Clamp(look, ControlSettings.LookMin, ControlSettings.LookMax);
            if (Bindings != null) Bindings.Tuning.StickExponent =
                Mathf.Clamp(exponent, PadUserTuning.ExponentMin, PadUserTuning.ExponentMax);
            ControlsChanged?.Invoke();
        }

        public void SelectDevice(bool pad)
        {
            if (Listening) return;
            Pad = pad;
            Index = 0;
            Message = Conflict = "";
            Changed?.Invoke();
        }

        // Skip composite headers. Each direction remains independently assignable.
        bool Find(int requested, out InputAction action, out int slot, out string label)
        {
            action = null;
            slot = -1;
            label = "";
            if (Actions == null) return false;
            var map = (Pad ? Actions.Gamepad : Actions.Keyboard).Map;
            foreach (var def in DrivingActionCatalog.All)
            {
                if (!def.VisibleOn(Pad)) continue;
                var candidate = map.FindAction(def.Name);
                if (candidate == null) continue;
                for (int i = 0; i < candidate.bindings.Count; i++)
                {
                    var b = candidate.bindings[i];
                    if (b.isComposite || requested-- != 0) continue;
                    action = candidate;
                    slot = i;
                    string part = b.name switch
                    {
                        "negative" => " w lewo",
                        "positive" => " w prawo",
                        _ => ""
                    };
                    var key = Pad ? DrivingActionCatalog.GamepadControlLabel(b.effectivePath) :
                                    DrivingActionCatalog.KeyboardControlLabel(b.effectivePath);
                    if (string.IsNullOrEmpty(key))
                        key = action.GetBindingDisplayString(slot, InputBinding.DisplayStringOptions.DontIncludeInteractions);
                    label = def.LabelPl + part + "   " + (string.IsNullOrEmpty(key) ? b.effectivePath : key);
                    return true;
                }
            }
            return false;
        }

        public bool HasNext => Find(Index + 1, out _, out _, out _);
        public string Target => Find(Index, out _, out _, out var label) ? label : "Brak przypisań";
        public void Move(int direction)
        {
            if (Listening || !Find(Index + direction, out _, out _, out _)) return;
            Index += direction;
            Message = Conflict = "";
            Changed?.Invoke();
        }

        public void Listen()
        {
            if (Listening || (Pad && !PadPresent) || !Find(Index, out var action, out int slot, out _)) return;
            Message = Pad ? "Naciśnij przycisk pada" : "Naciśnij klawisz";
            Conflict = "";
            operation = Actions.StartRebind(action, slot, Pad, changed =>
            {
                operation = null;
                Message = changed ? "Przypisano" : "Anulowano";
                if (changed)
                {
                    var name = DrivingActions.FindConflict(action.actionMap, action.bindings[slot].effectivePath, action, slot);
                    if (name != null) Conflict = "To samo przypisanie ma też " + (DrivingActionCatalog.Find(name)?.LabelPl ?? name);
                    if (Bindings != null) Bindings.OverridesJson = Actions.SaveOverrides();
                    BindingsChanged?.Invoke();
                }
                Changed?.Invoke();
            });
            Changed?.Invoke();
        }

        public void Cancel() => operation?.Cancel();
        public void Dispose() => Cancel();

        public void TestWheel()
        {
            if (Wheel == null || !Wheel.Connected) Sample = "Podłącz kierownicę";
            else if (Parked?.Invoke() != true) Sample = "Najpierw zatrzymaj pojazd";
            else Sample = $"Skręt {Wheel.RawSteer:F2}   Gaz {Wheel.RawThrottle:F2}   Hamulec {Wheel.RawBrake:F2}   Sprzęgło {Wheel.RawClutch:F2}";
            Changed?.Invoke();
        }
    }
}
