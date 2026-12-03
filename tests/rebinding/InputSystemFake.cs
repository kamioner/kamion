using System;
using System.Collections.Generic;
using System.Text.Json;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine
{
    public struct Vector2 { }
    public struct Vector3 { }
    public static class Application { public static bool isPlaying => false; }
    public static class Object
    {
        public static void Destroy(object value) { }
        public static void DestroyImmediate(object value) { }
    }
    public static class Debug { public static void LogWarning(string message) => Console.WriteLine(message); }
}

namespace Game.Controls
{
    public enum TurnSignalRequest { None, Left, Right, Hazard }
    public sealed class InputBindingsStore
    {
        public string OverridesJson;
        public void SaveToFile(string path) => throw new NotSupportedException();
    }
}

namespace UnityEngine.InputSystem.LowLevel
{
    public struct StateEvent { }
    public struct DeltaStateEvent { }
    public struct DeviceConfigurationEvent { }

    // Copies of the real event pointer share its handled state.
    public sealed class InputEventPtr
    {
        public readonly IReadOnlyDictionary<string, float> Values;
        public bool handled;
        readonly Type eventType;
        public InputEventPtr(IReadOnlyDictionary<string, float> values, Type eventType) =>
            (Values, this.eventType) = (values, eventType);
        public bool IsA<T>() => eventType == typeof(T);
    }
}

namespace UnityEngine.InputSystem
{
    public enum InputDeviceChange { Added, Removed, Disconnected }
    public class InputDevice { }

    public sealed class Gamepad : InputDevice
    {
        public static readonly List<Gamepad> Connected = new();
        public static (int Count, IReadOnlyList<Gamepad> Devices) all => (Connected.Count, Connected);
    }

    public sealed class Keyboard : InputDevice
    {
        public readonly InputControl backspaceKey = new("<Keyboard>/backspace");
        readonly HashSet<string> pressedKeys = new();

        public bool IsPressed(string path) => pressedKeys.Contains(path);

        public void Apply(InputEventPtr input)
        {
            if (input.IsA<StateEvent>()) pressedKeys.Clear();
            else if (!input.IsA<DeltaStateEvent>()) return;

            foreach (var (path, value) in input.Values)
            {
                if (value > 0f) pressedKeys.Add(path);
                else pressedKeys.Remove(path);
            }
        }
    }

    public sealed class InputControl
    {
        public InputDevice device;
        public readonly string Path;
        public InputControl(string path, InputDevice owner = null) => (Path, device) = (path, owner);
        public bool ReadValueFromEvent(InputEventPtr input, out float value)
        {
            if (!input.IsA<StateEvent>() && !input.IsA<DeltaStateEvent>()) throw new ArgumentException();
            return input.Values.TryGetValue(Path, out value) || input.IsA<StateEvent>();
        }
    }

    public static class InputSystem
    {
        public static event Action<InputDevice, InputDeviceChange> onDeviceChange;
        public static event Action<InputEventPtr, InputDevice> onEvent;
        public static int DeviceListeners => onDeviceChange?.GetInvocationList().Length ?? 0;
        public static int EventListeners => onEvent?.GetInvocationList().Length ?? 0;

        public static Gamepad Connect()
        {
            var pad = new Gamepad();
            Gamepad.Connected.Add(pad);
            onDeviceChange?.Invoke(pad, InputDeviceChange.Added);
            return pad;
        }

        public static void Disconnect(Gamepad pad)
        {
            Gamepad.Connected.Remove(pad);
            onDeviceChange?.Invoke(pad, InputDeviceChange.Removed);
            onDeviceChange?.Invoke(pad, InputDeviceChange.Disconnected);
        }

        public static InputEventPtr Send(InputDevice device, string path, float value = 1f, Type eventType = null) =>
            Dispatch(device, new InputEventPtr(new Dictionary<string, float> { [path] = value }, eventType ?? typeof(StateEvent)));

        static InputEventPtr Dispatch(InputDevice device, InputEventPtr input)
        {
            onEvent?.Invoke(input, device);
            if (!input.handled && device is Keyboard keyboard) keyboard.Apply(input);
            return input;
        }

        public static void Reset()
        {
            Gamepad.Connected.Clear();
            onDeviceChange = null;
            onEvent = null;
        }
    }

    public sealed class InputBinding
    {
        public bool isComposite => false;
        public string overridePath;
        public string path;
        public string effectivePath => overridePath ?? path;
    }

    public sealed class InputActionMap
    {
        public readonly List<InputAction> actions = new();
        public readonly List<InputBinding> bindings = new();
        public bool enabled { get; private set; }
        public void Enable() => enabled = true;
        public void Disable() => enabled = false;
        public InputAction FindAction(string name, bool throwIfNotFound) => actions.Find(action => action.name == name);
    }

    public sealed class InputAction
    {
        public readonly string name;
        public readonly InputActionMap actionMap;
        public readonly List<InputBinding> bindings = new();

        public InputAction(string name, InputActionMap map) => (this.name, actionMap) = (name, map);
        public bool WasPressedThisFrame() => false;
        public bool IsPressed() => false;
        public void ApplyBindingOverride(int index, string path) => bindings[index].overridePath = path;
    }

    public sealed class InputActionAsset
    {
        public string name;
        public readonly List<InputActionMap> actionMaps = new();
        readonly Dictionary<string, InputActionMap> maps = new();

        public static InputActionAsset FromJson(string json)
        {
            var asset = new InputActionAsset();
            using var doc = JsonDocument.Parse(json);
            foreach (var spec in doc.RootElement.GetProperty("maps").EnumerateArray())
            {
                var map = new InputActionMap();
                asset.maps.Add(spec.GetProperty("name").GetString(), map);
                asset.actionMaps.Add(map);
                foreach (var action in spec.GetProperty("actions").EnumerateArray())
                    map.actions.Add(new InputAction(action.GetProperty("name").GetString(), map));
                foreach (var entry in spec.GetProperty("bindings").EnumerateArray())
                {
                    var binding = new InputBinding { path = entry.GetProperty("path").GetString() };
                    map.FindAction(entry.GetProperty("action").GetString(), true).bindings.Add(binding);
                    map.bindings.Add(binding);
                }
            }
            return asset;
        }

        public InputActionMap FindActionMap(string name, bool throwIfNotFound) => maps[name];
        public void Enable() => actionMaps.ForEach(map => map.Enable());
        public void Disable() => actionMaps.ForEach(map => map.Disable());
        public string SaveBindingOverridesAsJson() => throw new NotSupportedException();
        public void LoadBindingOverridesFromJson(string json) => throw new NotSupportedException();
        public void RemoveAllBindingOverrides() => throw new NotSupportedException();
    }

    public static class InputActionRebindingExtensions
    {
        public static RebindingOperation PerformInteractiveRebinding(this InputAction action, int index)
        {
            if (action.actionMap.enabled) throw new InvalidOperationException("Action is enabled");
            if (index < 0 || index >= action.bindings.Count) throw new ArgumentOutOfRangeException(nameof(index));
            return new RebindingOperation(action, index);
        }

        public sealed class RebindingOperation : IDisposable
        {
            readonly InputAction action;
            readonly int index;
            Action<RebindingOperation> complete, cancel;
            string excluded, matching, cancelPath;
            public bool Started { get; private set; }
            public int Disposals { get; private set; }
            public InputControl selectedControl { get; private set; }

            public RebindingOperation(InputAction action, int index) => (this.action, this.index) = (action, index);
            public RebindingOperation WithControlsExcluding(string path) { excluded = path; return this; }
            public RebindingOperation WithCancelingThrough(string path) { cancelPath = path; return this; }
            public RebindingOperation WithControlsHavingToMatchPath(string path) { matching = path; return this; }
            public RebindingOperation WithTimeout(float seconds) => this;
            public RebindingOperation OnMatchWaitForAnother(float seconds) => this;
            public RebindingOperation OnComplete(Action<RebindingOperation> callback) { complete = callback; return this; }
            public RebindingOperation OnCancel(Action<RebindingOperation> callback) { cancel = callback; return this; }

            public RebindingOperation Start()
            {
                Started = true;
                InputSystem.onEvent += OnEvent;
                return this;
            }

            void OnEvent(InputEventPtr input, InputDevice device)
            {
                if (!Started || input.handled) return;
                if (!input.IsA<StateEvent>() && !input.IsA<DeltaStateEvent>()) return;
                if (input.Values.TryGetValue(cancelPath, out float value) && value > 0f)
                {
                    input.handled = true;
                    Cancel();
                    return;
                }

                foreach (var (path, magnitude) in input.Values)
                    if (magnitude > 0f && path != excluded && path.StartsWith(matching, StringComparison.Ordinal))
                        selectedControl = new InputControl(path, device);
            }

            public void Complete()
            {
                if (!Started || selectedControl == null) return;
                action.ApplyBindingOverride(index, selectedControl.Path);
                complete?.Invoke(this);
                Started = false;
            }

            public void Cancel()
            {
                if (!Started) return;
                cancel?.Invoke(this);
                Started = false;
            }

            public void Dispose()
            {
                Disposals++;
                InputSystem.onEvent -= OnEvent;
            }
        }
    }
}
