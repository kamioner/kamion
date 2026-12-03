// Unity types used by the offline spawn and streaming checks. Scene access and vehicle steering require Unity.
using System;

namespace UnityEngine
{
    public static class Mathf
    {
        public const float Deg2Rad = 0.017453292f;
        public const float Rad2Deg = 57.29578f;
        public static float Abs(float f) => Math.Abs(f);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Sqrt(float f) => (float)Math.Sqrt(f);
        public static float Sin(float f) => (float)Math.Sin(f);
        public static float Cos(float f) => (float)Math.Cos(f);
        public static float Atan(float f) => (float)Math.Atan(f);
        public static float Floor(float f) => (float)Math.Floor(f);
        public static int Clamp(int v, int lo, int hi) => Math.Clamp(v, lo, hi);
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float v) => a == b ? 0f : Clamp01((v - a) / (b - a));
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float d) => new Vector2(a.x * d, a.y * d);
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public float sqrMagnitude => Dot(this, this);
        public float magnitude => Mathf.Sqrt(sqrMagnitude);
        public static Vector3 up => new Vector3(0f, 1f, 0f);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 v, float d) => new Vector3(v.x * d, v.y * d, v.z * d);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static float SignedAngle(Vector3 from, Vector3 to, Vector3 axis) =>
            throw new NotSupportedException("Steering is outside the offline placement check");
    }

    public class MonoBehaviour { public Transform transform { get; } = new Transform(); }
    public sealed class Transform { public Vector3 position; }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
}

namespace Game.World
{
    /// <summary>Stand-in of the data part of the WorldBoundary MonoBehaviour (fields as in World/Runtime/WorldBoundary.cs).</summary>
    public sealed class WorldBoundary
    {
        public Closure[] closures = Array.Empty<Closure>();

        [Serializable]
        public struct Closure
        {
            public UnityEngine.Vector3 localPos;
            public float headingDeg;
            public Game.World.Streaming.TileSide exitSide;
            public float widthM;
            public string road;
            public float spanM;
        }
    }
}

namespace UnityEngine.SceneManagement
{
    public static class SceneUtility
    {
        public static int GetBuildIndexByScenePath(string path) => -1;
    }
}

namespace UnityEngine
{
    public sealed class TextAsset { public string text; }
    public static class Resources
    {
        public static T Load<T>(string path) => throw new NotSupportedException("Resources.Load requires Unity");
    }
    public static class JsonUtility
    {
        public static T FromJson<T>(string json) => System.Text.Json.JsonSerializer.Deserialize<T>(json,
            new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
    }
}
