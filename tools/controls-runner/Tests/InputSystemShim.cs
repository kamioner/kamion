using System;
using System.Collections.Generic;
using System.Text.Json;

namespace UnityEngine.InputSystem.Controls
{
    public class AxisControl
    {
        public float Value;
        public float ReadValue() => Value;
    }

    public sealed class ButtonControl : AxisControl
    {
        public bool isPressed => Value >= 0.5f;
    }
}

namespace UnityEngine.InputSystem
{
    public enum InputDeviceChange { Added, Removed, Disconnected, Reconnected }

    public class InputDevice
    {
        public bool added { get; internal set; }
        public (string product, string capabilities) description;
        public readonly Dictionary<string, object> Controls = new Dictionary<string, object>();

        public T TryGetChildControl<T>(string path) where T : class
            => Controls.TryGetValue(path, out var control) ? control as T : null;
    }

    public sealed class Joystick : InputDevice { }

    public static class InputSystem
    {
        static readonly List<InputDevice> Devices = new List<InputDevice>();
        public static IReadOnlyList<InputDevice> devices => Devices;
        public static event Action<InputDevice, InputDeviceChange> onDeviceChange;

        public static void Connect(InputDevice device, InputDeviceChange change = InputDeviceChange.Added)
        {
            Devices.Add(device);
            device.added = true;
            onDeviceChange?.Invoke(device, change);
        }

        public static void Disconnect(InputDevice device, InputDeviceChange change = InputDeviceChange.Removed)
        {
            Devices.Remove(device);
            device.added = false;
            onDeviceChange?.Invoke(device, change);
        }

        public static void Reset()
        {
            foreach (var device in Devices) device.added = false;
            Devices.Clear();
        }
    }
}

namespace UnityEngine.InputSystem.HID
{
    public static class HID
    {
        public struct HIDDeviceDescriptor
        {
            public int vendorId, productId;

            public static HIDDeviceDescriptor FromJson(string json)
                => JsonSerializer.Deserialize<HIDDeviceDescriptor>(json, new JsonSerializerOptions { IncludeFields = true });
        }
    }
}
