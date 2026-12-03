using System;
using System.Reflection;
using System.Text.Json;

namespace UnityEngine
{
    static class PlayerPrefs
    {
        public static bool HasKey(string key) => false;
        public static string GetString(string key, string fallback) => fallback;
        public static int GetInt(string key, int fallback) => fallback;
        public static float GetFloat(string key, float fallback) => fallback;
    }

    static class Mathf
    {
        public static bool Approximately(float a, float b) =>
            Math.Abs(a - b) < Math.Max(1e-6f * Math.Max(Math.Abs(a), Math.Abs(b)), float.Epsilon * 8);
        public static float Clamp(float value, float min, float max) => Math.Clamp(value, min, max);
        public static int Clamp(int value, int min, int max) => Math.Clamp(value, min, max);
        public static float Clamp01(float value) => Clamp(value, 0f, 1f);
        public static float Round(float value) => MathF.Round(value);
    }

    static class JsonUtility
    {
        static readonly JsonSerializerOptions Fields = new JsonSerializerOptions
        {
            IncludeFields = true,
            IgnoreReadOnlyProperties = true
        };
        static readonly JsonSerializerOptions Pretty = new JsonSerializerOptions(Fields) { WriteIndented = true };

        public static string ToJson(object value, bool prettyPrint) =>
            JsonSerializer.Serialize(value, prettyPrint ? Pretty : Fields);

        public static void FromJsonOverwrite(string json, object target)
        {
            using var document = JsonDocument.Parse(json);
            OverwriteObject(document.RootElement, target);
        }

        static void OverwriteObject(JsonElement json, object target)
        {
            foreach (var field in target.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                if (!json.TryGetProperty(field.Name, out var value)) continue;
                var existing = field.GetValue(target);
                if (value.ValueKind == JsonValueKind.Object && existing != null)
                    OverwriteObject(value, existing);
                else
                    field.SetValue(target, JsonSerializer.Deserialize(value.GetRawText(), field.FieldType, Fields));
            }
        }
    }
}
