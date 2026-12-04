using System;
using UnityEngine;

namespace UnityEngine
{
    sealed class RequireComponent : Attribute { public RequireComponent(Type component) { } }
    sealed class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int order) { } }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) => (this.x, this.y, this.z) = (x, y, z);
        public float magnitude => MathF.Sqrt(x*x + y*y + z*z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x+b.x, a.y+b.y, a.z+b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x-b.x, a.y-b.y, a.z-b.z);
        public static float Distance(Vector3 a, Vector3 b) => (a-b).magnitude;
        public static float Angle(Vector3 a, Vector3 b) =>
            MathF.Acos(Math.Clamp((a.x*b.x+a.y*b.y+a.z*b.z)/(a.magnitude*b.magnitude), -1f, 1f)) * (180f / MathF.PI);
    }

    public struct Vector2 { public Vector2(float x, float y) { } }
    public struct Color { public Color(float r, float g, float b, float a) { } }
    public struct Quaternion
    {
        public static Quaternion Euler(Vector3 euler) => default;
        public static Quaternion operator *(Quaternion a, Quaternion b) => default;
    }
    public struct Matrix4x4 { public Vector3 MultiplyPoint3x4(Vector3 point) => point; }
    public struct Bounds { public Vector3 center; }

    static class Mathf
    {
        public const float Deg2Rad = MathF.PI / 180f;
        public static int Clamp(int x, int min, int max) => Math.Clamp(x, min, max);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static float Min(float a, float b) => MathF.Min(a, b);
        public static float Abs(float x) => MathF.Abs(x);
        public static float Tan(float x) => MathF.Tan(x);
        public static int RoundToInt(float x) => (int)MathF.Round(x);
        public static int CeilToInt(float x) => (int)MathF.Ceiling(x);
    }

    public class MonoBehaviour
    {
        public readonly Transform transform = new Transform();
        public string name = "";
        protected T GetComponent<T>() where T : new() => new T();
        protected T GetComponentInParent<T>() where T : class => null;
        protected static void DontDestroyOnLoad(object obj) { }
        protected static void Destroy(object obj) { }
        protected static void DestroyImmediate(object obj) { }
    }
    public class Transform
    {
        public Vector3 position;
        public Vector3 forward = new Vector3(0, 0, 1);
        public Quaternion localRotation;
        public Transform root => this;
        public Vector3 InverseTransformPoint(Vector3 point) => point;
        public Vector3 TransformVector(Vector3 vector) => vector;
    }
    public class Camera : MonoBehaviour
    {
        public readonly GameObject gameObject = new GameObject("Camera");
        public Matrix4x4 worldToCameraMatrix;
        public bool enabled, allowMSAA, allowHDR, useOcclusionCulling;
        public float fieldOfView, nearClipPlane, farClipPlane, aspect;
        public int cullingMask;
        public CameraClearFlags clearFlags;
        public RenderTexture targetTexture;
        public new T GetComponent<T>() where T : class => null;
        public bool TryGetComponent<T>(out T component) where T : class { component = null; return false; }
        public void ResetAspect() { }
        public void Render() { }
    }
    public class GameObject
    {
        public GameObject(string name) { }
        public HideFlags hideFlags;
        public T AddComponent<T>() where T : new() => new T();
    }
    public enum CameraClearFlags { Skybox }
    public enum HideFlags { HideAndDontSave }
    public enum RenderTextureFormat { ARGB32 }
    public enum FilterMode { Trilinear, Bilinear }
    public class RenderTexture
    {
        public RenderTexture(int width, int height, int depth, RenderTextureFormat format) { }
        public string name;
        public int antiAliasing;
        public bool useMipMap, autoGenerateMips;
        public FilterMode filterMode;
        public void Create() { }
        public void Release() { }
    }
    public class Material
    {
        public Material(Material source = null) { }
        public string name;
        public void SetTexture(string property, RenderTexture texture) { }
        public void SetTextureScale(string property, Vector2 scale) { }
        public void SetTextureOffset(string property, Vector2 offset) { }
        public void SetColor(string property, Color color) { }
    }
    public class Renderer
    {
        public bool forceRenderingOff, isVisible;
        public Bounds bounds;
        public Material sharedMaterial = new Material();
    }
    public class LODGroup { public LOD[] GetLODs() => Array.Empty<LOD>(); }
    public struct LOD { public Renderer[] renderers; }
    static class QualitySettings { public static int GetQualityLevel() => 2; }
    static class Application { public static bool isPlaying => false; }
    static class Time { public static float deltaTime; public static int frameCount; }
}

namespace UnityEngine.Rendering
{
    public struct ScriptableRenderContext { }
    static class RenderPipelineManager
    {
        public static event Action<ScriptableRenderContext, Camera> beginCameraRendering, endCameraRendering;
    }
}

namespace UnityEngine.Rendering.Universal
{
    public enum AntialiasingMode { None }
    public enum CameraOverrideOption { Off }
    public class UniversalAdditionalCameraData
    {
        public bool renderShadows, renderPostProcessing;
        public AntialiasingMode antialiasing;
        public CameraOverrideOption requiresDepthOption, requiresColorOption;
        public void SetRenderer(int index) { }
    }
}

namespace Game.Core
{
    public enum ExtraViewKind { Mirror }
    public interface IExtraViewCamera { ExtraViewKind Kind { get; } float LodScale { get; } }
    static class ExtraViewLod { public static void Hook() { } }
    static class MirrorOverrides
    {
        public static int? Cap, MainMinHeight, Msaa;
        public static float? Resolution, LodScale, FarClip;
        public static bool? DueSchedule, Post, Shadows;
        public static bool Legacy, Suspended, TierPost, TierShadows;
        public static int TierMainMinWidth, TierMainMinHeight, TierMsaa = 1;
        public static float TierResolution = 1f, WindowPixelHeight, TierWindowTexelsPerPixel;
    }
}

namespace Game.Vehicle.Runtime
{
    class TruckVisualRig : MonoBehaviour { public LODGroup interiorGroup; }
    static class MirrorOptics
    {
        public static float NearClipFor(int cls, float distance, bool legacy) => throw new NotSupportedException();
        public static float NearClipBeyondGlass(Vector3 position, Vector3 forward, Bounds bounds) => throw new NotSupportedException();
    }
}
