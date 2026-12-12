using System.Reflection;
using System.Text.Json;

public sealed class FixtureLaunchArguments(string tier)
{
    public string GetLaunchArgument(string key) => key == "tier" ? tier : null;
}

namespace UnityEngine
{
    public sealed class TooltipAttribute(string text) : Attribute { public string Text { get; } = text; }
    public enum RuntimePlatform { WindowsPlayer, OSXPlayer, LinuxPlayer }
    public enum FullScreenMode { Windowed, FullScreenWindow, ExclusiveFullScreen }
    public struct RefreshRate { public uint numerator, denominator; }
    public struct Resolution { public int width, height; public RefreshRate refreshRateRatio; }

    public static class Application
    {
        public static string persistentDataPath;
        public static int targetFrameRate;
        public static RuntimePlatform platform => RuntimePlatform.WindowsPlayer;
        public static bool isEditor => false;
    }

    public static class Screen
    {
        public static int width = 1920, height = 1080;
        public static Resolution currentResolution => new() { width = width, height = height };
        public static Resolution mainWindowDisplayInfo => currentResolution;
        public static Resolution[] resolutions => [currentResolution];
        public static FullScreenMode fullScreenMode;
        public static void SetResolution(int w, int h, FullScreenMode mode, RefreshRate rate = default)
        {
            width = w;
            height = h;
            fullScreenMode = mode;
        }
    }

    public static class SystemInfo
    {
        public static string graphicsDeviceName, deviceModel;
        public static int graphicsMemorySize, systemMemorySize;
        public static Rendering.GraphicsDeviceType graphicsDeviceType;
    }

    public static class QualitySettings
    {
        public static string[] names = ["Low", "Medium", "High", "Ultra"];
        public static int level, vSyncCount;
        public static int GetQualityLevel() => level;
        public static void SetQualityLevel(int index, bool applyExpensiveChanges) => level = index;
    }

    public static class PlayerPrefs
    {
        static readonly Dictionary<string, object> values = new();
        public static bool HasKey(string key) => values.ContainsKey(key);
        public static string GetString(string key, string fallback) => (string)values.GetValueOrDefault(key, fallback);
        public static int GetInt(string key, int fallback) => (int)values.GetValueOrDefault(key, fallback);
        public static float GetFloat(string key, float fallback) => (float)values.GetValueOrDefault(key, fallback);
        public static void SetInt(string key, int value) => values[key] = value;
        public static void SetString(string key, string value) => values[key] = value;
        public static void DeleteKey(string key) => values.Remove(key);
        public static void Save() {}
        public static void ClearFixture() => values.Clear();
    }

    public static class Mathf
    {
        public static bool Approximately(float a, float b) => MathF.Abs(a - b) < 1e-6f;
        public static float Round(float x) => MathF.Round(x);
        public static float Clamp(float x, float min, float max) => Math.Clamp(x, min, max);
        public static int Clamp(int x, int min, int max) => Math.Clamp(x, min, max);
        public static float Clamp01(float x) => Math.Clamp(x, 0f, 1f);
    }

    public static class JsonUtility
    {
        static readonly JsonSerializerOptions Options = new() { IncludeFields = true, WriteIndented = true };
        public static string ToJson(object value, bool pretty) => JsonSerializer.Serialize(value, Options);
        public static void FromJsonOverwrite(string json, object target)
        {
            using var doc = JsonDocument.Parse(json);
            foreach (var property in doc.RootElement.EnumerateObject())
            {
                FieldInfo field = target.GetType().GetField(property.Name, BindingFlags.Instance | BindingFlags.Public);
                if (field != null) field.SetValue(target, property.Value.Deserialize(field.FieldType, Options));
            }
        }
    }

    public static class AudioListener { public static float volume; }
    public static class Debug
    {
        public static void Log(object value) => Console.WriteLine(value);
        public static void LogWarning(object value) => Console.Error.WriteLine(value);
    }
}

namespace UnityEngine.Rendering { public enum GraphicsDeviceType { Direct3D11, Direct3D12 } }
namespace Game.Controls { public static class UiPreferences { public static float HudScale; } }
namespace Game.Rendering
{
    public static class QualityProfile
    {
        public static QualityProfileFixture Load() => throw new InvalidOperationException("Desktop branch expected.");
    }

    public sealed class QualityProfileFixture
    {
        public string TierForDevice(string gpu, string device, int ram, out string why) =>
            throw new InvalidOperationException("Desktop branch expected.");
    }
}
