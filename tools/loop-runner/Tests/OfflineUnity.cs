using System;
using System.Text.Json;

// Offline adapters for Unity types. Only public fields participate in save files.
namespace UnityEngine
{
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) => (this.x, this.y, this.z) = (x, y, z);
    }

    public static class JsonUtility
    {
        static readonly JsonSerializerOptions Options = new() { IncludeFields = true, IgnoreReadOnlyProperties = true };
        public static string ToJson(object value, bool pretty = false) => JsonSerializer.Serialize(value, Options);
        public static T FromJson<T>(string text)
        {
            var value = JsonSerializer.Deserialize<T>(text, Options);
            using var doc = JsonDocument.Parse(text);
            foreach (var field in typeof(T).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
                if (field.IsDefined(typeof(SerializeField), false) && doc.RootElement.TryGetProperty(field.Name, out var data))
                    field.SetValue(value, data.Deserialize(field.FieldType, Options));
            return value;
        }
        public static void FromJsonOverwrite(string text, object target)
        {
            using var doc = JsonDocument.Parse(text);
            foreach (var field in target.GetType().GetFields())
                if (!field.IsStatic && doc.RootElement.TryGetProperty(field.Name, out var value))
                    field.SetValue(target, value.Deserialize(field.FieldType, Options));
        }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class SerializeField : Attribute { }

    public sealed class TextAsset { public string text; }

    public static class Resources
    {
        public static T Load<T>(string path) where T : class => null;
    }

    public static class Application
    {
        public static string persistentDataPath => System.IO.Path.GetTempPath();
    }

    public static class PlayerPrefs
    {
        public static void SetString(string key, string value) { }
        public static void Save() { }
        public static bool HasKey(string key) => false;
        public static string GetString(string key, string fallback) => fallback;
        public static int GetInt(string key, int fallback) => fallback;
        public static float GetFloat(string key, float fallback) => fallback;
    }

    public static class Mathf
    {
        public static bool Approximately(float a, float b) => Math.Abs(a - b) < 1e-6f;
        public static float Round(float a) => MathF.Round(a);
        public static float Clamp(float v, float a, float b) => Math.Clamp(v, a, b);
        public static int Clamp(int v, int a, int b) => Math.Clamp(v, a, b);
    }
}
