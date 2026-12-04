// The runner calls the pure NightWindows methods. These types provide only enough Unity API to compile the source.
namespace UnityEngine
{
    public static class Mathf
    {
        public static float Clamp01(float value) => Math.Clamp(value, 0f, 1f);
        public static float Repeat(float value, float length) => Math.Clamp(value - MathF.Floor(value / length) * length, 0f, length);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float value) => a == b ? 0f : Clamp01((value - a) / (b - a));
        public static float SmoothStep(float a, float b, float t)
        {
            t = Clamp01(t);
            return a + (b - a) * (t * t * (3f - 2f * t));
        }
    }

    public readonly record struct Vector4(float x, float y, float z, float w)
    {
        public static Vector4 operator *(Vector4 v, float t) => new(v.x * t, v.y * t, v.z * t, v.w * t);
    }

    public class Texture2D { public int width, height; }
    public static class Shader
    {
        public static int PropertyToID(string name) => 0;
        public static void SetGlobalVector(int id, Vector4 value) => throw new NotSupportedException();
        public static void SetGlobalVector(string name, Vector4 value) => throw new NotSupportedException();
        public static void SetGlobalTexture(int id, Texture2D value) => throw new NotSupportedException();
    }
    public static class Resources { public static T Load<T>(string path) => throw new NotSupportedException(); }
    public static class Debug { public static void LogWarning(string message) => throw new NotSupportedException(); }
}

namespace Game.Rendering
{
    public static class QualityProfileApplier
    {
        public static bool HasCurrent => false;
        public static Profile Current => throw new NotSupportedException();
        public readonly record struct Profile(bool nightWindowsOff);
    }
}
