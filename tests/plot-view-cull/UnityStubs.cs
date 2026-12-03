using System;

namespace Game.Core
{
    public interface IExtraViewCamera { }
}

namespace UnityEngine
{
    public class Object
    {
        public static MeshRenderer[] Meshes = Array.Empty<MeshRenderer>();
        public static T FindAnyObjectByType<T>() where T : Object => null;
        public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode) =>
            typeof(T) == typeof(MeshRenderer) ? (T[])(object)Meshes : Array.Empty<T>();
    }

    public enum FindObjectsSortMode { None }
    public sealed class ExecuteAlways : Attribute { }
    public sealed class Tooltip : Attribute { public Tooltip(string text) { } }
    public class MonoBehaviour : Object { }
    public sealed class GameObject { public int layer; public bool activeInHierarchy = true; }

    public sealed class Transform
    {
        public Vector3 position;
        public Transform parent;
        public string name;
        public Vector3 TransformPoint(Vector3 point) => point;
    }

    public readonly struct Vector3 { public static float Distance(Vector3 a, Vector3 b) => 0f; }

    public readonly struct Bounds
    {
        readonly float distance;
        public Bounds(float distance) => this.distance = distance;
        public float SqrDistance(Vector3 point) => distance * distance;
    }

    public sealed class Camera : Object, Game.Core.IExtraViewCamera
    {
        public bool ExtraView;
        public Transform transform = new();
        public float fieldOfView = 60f;
        public float farClipPlane = 1000f;
        public int cullingMask = -1;

        public bool TryGetComponent<T>(out T component) where T : class
        {
            component = ExtraView ? this as T : null;
            return component != null;
        }
    }

    public class Renderer : Object
    {
        public Bounds bounds;
        public bool forceRenderingOff;
        public bool enabled = true;
        public GameObject gameObject = new();
        public Transform transform = new();
        public Material[] sharedMaterials = Array.Empty<Material>();
        public Rendering.ShadowCastingMode shadowCastingMode = Rendering.ShadowCastingMode.On;
        readonly MeshFilter meshFilter = new();
        public T GetComponent<T>() where T : class => meshFilter as T;
    }

    public sealed class MeshRenderer : Renderer { }
    public sealed class MeshFilter { public Mesh sharedMesh = new(); }
    public sealed class Mesh
    {
        public string name;
        public int subMeshCount = 1;
        public uint GetIndexCount(int index) => 6;
    }
    public sealed class Material { public string name; public Shader shader; }
    public sealed class Shader { public string name; }
    public sealed class LODGroup : Object
    {
        public Transform transform;
        public Vector3 localReferencePoint;
        public float size;
        public LOD[] GetLODs() => Array.Empty<LOD>();
    }
    public struct LOD { public Renderer[] renderers; public float screenRelativeTransitionHeight; }
    public static class QualitySettings { public static float lodBias = 1f; }
    public static class GeometryUtility
    {
        public static object CalculateFrustumPlanes(Camera camera) => null;
        public static bool TestPlanesAABB(object planes, Bounds bounds) => true;
    }
    public static class Mathf
    {
        public const float Deg2Rad = MathF.PI / 180f;
        public static float Tan(float value) => MathF.Tan(value);
        public static float Sqrt(float value) => MathF.Sqrt(value);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
    }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On }
    public struct ScriptableRenderContext { }
    public static class RenderPipelineManager
    {
        public static event Action<ScriptableRenderContext, Camera> beginCameraRendering;
        public static event Action<ScriptableRenderContext, Camera> endCameraRendering;
        public static void Begin(Camera cam) => beginCameraRendering?.Invoke(default, cam);
        public static void End(Camera cam) => endCameraRendering?.Invoke(default, cam);
    }
}
