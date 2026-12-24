// Minimal UnityEngine / Game.Rendering stand-in so the real WorldSkyVisibility.cs compiles in .NET unchanged
// (pattern of tools/hud-runner, ADR 0243). Transforms are translation-only with identity rotation, exactly how
// WorldRegionRoot.PlaceAt places the streamed tile roots (position only). Scene graph and real rendering
// require Unity; the shader-global writes are recorded in Shader so the tests can assert on them.
using System;
using System.Collections.Generic;
using System.Reflection;

namespace UnityEngine
{
    public static class Mathf
    {
        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0f, 0f);
        public float this[int i]
        {
            get => i == 0 ? x : y;
            set { if (i == 0) x = value; else y = value; }
        }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public float sqrMagnitude => Dot(this, this);
        public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public Vector3 normalized => magnitude > 1e-6f ? this * (1f / magnitude) : zero;
        public static Vector3 zero => new Vector3(0f, 0f, 0f);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator *(Vector3 v, float d) => new Vector3(v.x * d, v.y * d, v.z * d);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Vector4 zero => new Vector4(0f, 0f, 0f, 0f);
    }

    public class Texture2D
    {
        public int width, height;
        public Texture2D(int w, int h) { width = w; height = h; }
    }

    /// <summary>Records the global shader state so tests can assert which tile pushed it.</summary>
    public static class Shader
    {
        static readonly Dictionary<string, int> s_Ids = new Dictionary<string, int>();
        static readonly Dictionary<int, object> s_Globals = new Dictionary<int, object>();
        public static int SetGlobalTextureCalls;

        public static int PropertyToID(string name)
        {
            if (!s_Ids.TryGetValue(name, out int id)) { id = s_Ids.Count + 1; s_Ids[name] = id; }
            return id;
        }
        public static void SetGlobalTexture(int id, Texture2D t) { SetGlobalTextureCalls++; s_Globals[id] = t; }
        public static void SetGlobalVector(int id, Vector4 v) => s_Globals[id] = v;
        public static Texture2D GetGlobalTexture(int id) => s_Globals.TryGetValue(id, out var v) ? (Texture2D)v : null;
        public static Vector4 GetGlobalVector(int id) => s_Globals.TryGetValue(id, out var v) ? (Vector4)v : Vector4.zero;
        public static void ResetCounters() => SetGlobalTextureCalls = 0;
    }

    public class Object
    {
        public static void DestroyImmediate(Object o)
        {
            if (o is GameObject go) go.DestroyComponents();
        }
    }

    public class Component : Object
    {
        public Transform transform { get; set; }
        public GameObject gameObject { get; set; }
        public bool isActiveAndEnabled = true;
    }

    public class MonoBehaviour : Component { }

    public sealed class Transform
    {
        public Vector3 position;
        public Vector3 forward = new Vector3(0f, 0f, -1f);
        public Vector3 TransformPoint(Vector3 p) => position + p;
        public Vector3 InverseTransformPoint(Vector3 w) => w - position;
        public Vector3 InverseTransformDirection(Vector3 d) => d;
    }

    public class GameObject : Object
    {
        public string name;
        public Transform transform = new Transform();
        readonly List<Component> m_Comps = new List<Component>();

        public GameObject(string name) { this.name = name; }

        public T AddComponent<T>() where T : Component, new()
        {
            var c = new T { transform = transform, gameObject = this };
            m_Comps.Add(c);
            Invoke(c, "OnEnable");
            return c;
        }

        public void DestroyComponents()
        {
            foreach (var c in m_Comps) Invoke(c, "OnDisable");
            m_Comps.Clear();
        }

        static void Invoke(Component c, string method)
            => c.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(c, null);
    }

    public class Camera : Component
    {
        public static Camera main;
    }

    public class Light : Component
    {
        public float intensity = 1f;
    }

    public static class RenderSettings
    {
        public static Light sun;
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ExecuteAlwaysAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class DisallowMultipleComponentAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
}

namespace UnityEngine.Rendering
{
    public struct ScriptableRenderContext { }

    public static class RenderPipelineManager
    {
        public static event Action<ScriptableRenderContext, List<UnityEngine.Camera>> beginContextRendering;

        /// <summary>Test hook: one beginContextRendering invocation per rendered frame, as in URP.</summary>
        public static void RaiseBeginFrame(List<UnityEngine.Camera> cams)
            => beginContextRendering?.Invoke(default(ScriptableRenderContext), cams);
    }
}

namespace Game.Rendering
{
    // The standalone harness registers only the main camera, without a URP camera stack.
    public static class ViewCameraResolver
    {
        public static UnityEngine.Camera Resolve(UnityEngine.Camera explicitCamera) =>
            explicitCamera != null && explicitCamera.isActiveAndEnabled ? explicitCamera : UnityEngine.Camera.main;
    }

    public class QualityProfile
    {
        public struct Tier
        {
            public bool worldSkyVisOff;
            public bool worldBakedSunOff;
        }
    }

    public static class QualityProfileApplier
    {
        public static bool HasCurrent => false;
        public static QualityProfile.Tier Current => default(QualityProfile.Tier);
    }
}
