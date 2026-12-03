using System;
using System.Reflection;
using System.Text.Json;

namespace UnityEngine
{
    internal static class JsonUtility
    {
        static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            IncludeFields = true,
            IgnoreReadOnlyProperties = true,
            WriteIndented = true
        };

        public static string ToJson(object value, bool prettyPrint) => JsonSerializer.Serialize(value, Options);

        public static void FromJsonOverwrite(string json, object target)
        {
            using var document = JsonDocument.Parse(json);
            foreach (var field in target.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                if (!document.RootElement.TryGetProperty(field.Name, out var value)) continue;
                if (field.GetValue(target) is object child && value.ValueKind == JsonValueKind.Object)
                    FromJsonOverwrite(value.GetRawText(), child);
                else
                    field.SetValue(target, value.Deserialize(field.FieldType, Options));
            }
        }
    }

    internal static class Mathf
    {
        public static bool Approximately(float a, float b) => Math.Abs(b - a) < Math.Max(1e-6f * Math.Max(Math.Abs(a), Math.Abs(b)), float.Epsilon * 8);
        public static float Round(float value) => MathF.Round(value);
        public static float Clamp(float value, float min, float max) => Math.Clamp(value, min, max);
        public static int Clamp(int value, int min, int max) => Math.Clamp(value, min, max);
        public static float Clamp01(float value) => Clamp(value, 0, 1);
    }

    internal enum RuntimePlatform { WindowsPlayer, OSXPlayer, LinuxPlayer, WindowsEditor }
    public enum FullScreenMode { Windowed, ExclusiveFullScreen, FullScreenWindow }

    internal struct RefreshRate { public uint numerator, denominator; }
    internal struct Resolution { public int width, height; public RefreshRate refreshRateRatio; }

    internal static class Screen
    {
        public static int width = 1920, height = 1080;
        public static FullScreenMode fullScreenMode = FullScreenMode.FullScreenWindow;
        public static Resolution currentResolution = new Resolution
        {
            width = 1920, height = 1080, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 }
        };
        public static Resolution mainWindowDisplayInfo => currentResolution;
        public static Resolution[] resolutions => new[] { currentResolution };
        public static void SetResolution(int w, int h, FullScreenMode mode) => SetResolution(w, h, mode, currentResolution.refreshRateRatio);

        public static void SetResolution(int w, int h, FullScreenMode mode, RefreshRate refreshRate)
        {
            width = w;
            height = h;
            fullScreenMode = mode;
            currentResolution.refreshRateRatio = refreshRate;
        }
    }

    internal static class Application
    {
        public static string persistentDataPath;
        public static RuntimePlatform platform = RuntimePlatform.WindowsPlayer;
        public static bool isEditor => platform == RuntimePlatform.WindowsEditor;
        public static int targetFrameRate;
    }

    internal static class SystemInfo { public static Rendering.GraphicsDeviceType graphicsDeviceType => Rendering.GraphicsDeviceType.Direct3D11; }
    internal static class QualitySettings { public static int vSyncCount; }
    internal static class AudioListener { public static float volume; }
    internal static class PlayerPrefs
    {
        public static bool HasKey(string key) => false;
        public static string GetString(string key, string fallback) => fallback;
        public static int GetInt(string key, int fallback) => fallback;
        public static float GetFloat(string key, float fallback) => fallback;
    }

    internal static class Debug
    {
        public static void Log(object message) => Console.Error.WriteLine(message);
        public static void LogWarning(object message) => Console.Error.WriteLine(message);
    }
}

namespace UnityEngine.Rendering
{
    internal enum GraphicsDeviceType { Direct3D11, Direct3D12 }
}

namespace Game.Controls
{
    internal static class UiPreferences { public static float HudScale { get; set; } }
}

namespace Game.Rendering
{
    internal static class PcTierChoice
    {
        public static string AutoTierName() => "High";
        public static void ApplyAtStartup(string level) { }
        public static bool ApplyFromMenu(string level, object hardware) => true;
    }

    internal static class PcGraphicsTiers { public static object DetectHardware() => null; }
}
