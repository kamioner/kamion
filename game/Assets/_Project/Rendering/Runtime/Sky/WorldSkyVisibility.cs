using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Rendering
{
    /// <summary>
    /// Baked ground lighting of a static world region (ADR 0064): one RGBA8 map in region-root XZ, made by the import
    /// pipeline (<c>Game.World.Import.WorldSkyBake</c>), read by <c>Kamion/World PBR</c> and <c>Kamion/World Surface</c>
    /// through <c>KamionWorldGI.hlsl</c>.
    /// R = cosine-weighted sky visibility at ground level (buildings, bridges, walls, parked vehicles solid; tree crowns
    /// porous), G/B = sun visibility at ground level for the baked sun directions (<see cref="sunDirs"/>; far shadows beyond
    /// the realtime shadow distance), A = ground height ((A·255)·heightStep + heightBase, region-root space).
    /// Time-of-day independent for R; G/B are used only while the live sun matches a baked direction within 3°.
    /// Per tier: <see cref="QualityProfile.Tier.worldSkyVisOff"/> and <see cref="QualityProfile.Tier.worldBakedSunOff"/>;
    /// launch args <c>rq_worldgi 0|1</c>, <c>rq_worldsun 0|1</c> (<see cref="RenderOverrides"/>).
    /// Cost: one bilinear fetch + ~25 ALU per world pixel, no keywords, no variants.
    /// With additive tile streaming several instances are enabled at once, but only the tile under the camera
    /// (in the cab: the vehicle's tile) pushes the globals — a later-loaded neighbour must not overwrite them.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class WorldSkyVisibility : MonoBehaviour
    {
        public Texture2D map;
        [Tooltip("Region-root XZ (E, N) of the map's texel-(0,0) corner")] public Vector2 originLocal;
        [Tooltip("Metres per texel")] public float texelM = 1f;
        [Tooltip("Ground height of A = 0, region-root space (m)")] public float heightBase;
        [Tooltip("Metres per A step (1/255)")] public float heightStep = 0.3f;
        [Tooltip("Directions towards the sun of the G and B channels, region-root space (zero = unused)")]
        public Vector3[] sunDirs = new Vector3[2];
        [Tooltip("Preset names baked into G and B (documentation)")] public string[] sunPresets = new string[2];
        [Tooltip("Radiance of the occluders relative to the sky they hide (ambient = vis + (1 - vis) · bounce). WORKING_VALUE")]
        [Range(0f, 1f)] public float bounce = 0.3f;

        public static WorldSkyVisibility Active { get; private set; }

        // Additive streaming keeps several region-root tiles enabled at once; the shader has a single rect, so only
        // the tile under the focus (camera — in the cab that is the vehicle's tile) may push the globals.
        static readonly List<WorldSkyVisibility> s_Enabled = new List<WorldSkyVisibility>();

        static readonly int k_Map = Shader.PropertyToID("_KamionGIMap");
        static readonly int k_Rect = Shader.PropertyToID("_KamionGIRect");
        static readonly int k_Height = Shader.PropertyToID("_KamionGIHeight");
        static readonly int k_Sun = Shader.PropertyToID("_KamionGISun");

        /// <summary>Active sun channel weights (G, B) for the current sun direction; zero when it matches no baked one.</summary>
        public Vector2 SunWeights(Vector3 towardsSunWorld)
        {
            var w = Vector2.zero;
            if (sunDirs == null) return w;
            Vector3 local = transform.InverseTransformDirection(towardsSunWorld).normalized;
            for (int i = 0; i < sunDirs.Length && i < 2; i++)
            {
                if (sunDirs[i].sqrMagnitude < 0.5f) continue;
                if (Vector3.Dot(local, sunDirs[i].normalized) > 0.99863f) { w[i] = 1f; break; }   // cos 3°
            }
            return w;
        }

        void OnEnable()
        {
            if (!s_Enabled.Contains(this)) s_Enabled.Add(this);
            RenderPipelineManager.beginContextRendering += OnBeginRendering;
            if (Active == null) { Active = this; Push(); }
        }

        void OnDisable()
        {
            RenderPipelineManager.beginContextRendering -= OnBeginRendering;
            s_Enabled.Remove(this);
            if (Active == this)
            {
                Active = null;
                // Hand over to a remaining enabled tile instead of zeroing the globals while another tile is
                // still loaded (streaming unloads the scenes one by one).
                var next = PickActive(FocusPoint(null));
                if (next != null) { Active = next; next.Push(); }
                else
                {
                    Shader.SetGlobalVector(k_Height, Vector4.zero);   // strength 0 = off
                    Shader.SetGlobalVector(k_Sun, Vector4.zero);
                }
            }
        }

        // Before every frame (also editor / batch control-camera renders): floating-origin shifts, preset and tier switches.
        // Only the tile containing the focus pushes, so a tile streamed in later cannot overwrite the map of the
        // tile the vehicle/camera is in. Cost: one read-only scan per enabled tile + a single Push (was: one Push each).
        void OnBeginRendering(ScriptableRenderContext ctx, List<Camera> cams)
        {
            if (PickActive(FocusPoint(cams)) != this) return;
            Active = this;
            Push();
        }

        /// <summary>The enabled tile whose map rect contains <paramref name="focus"/>; when none does (e.g. a menu camera
        /// outside every tile) the first enabled one, so a map stays on screen. Null when nothing is enabled.</summary>
        static WorldSkyVisibility PickActive(Vector3 focus)
        {
            WorldSkyVisibility first = null;
            for (int i = 0; i < s_Enabled.Count; i++)
            {
                var v = s_Enabled[i];
                if (v == null || v.map == null) continue;
                if (first == null) first = v;
                if (v.Contains(focus)) return v;
            }
            return first;
        }

        // The vehicle has no static handle in Game.Core; the rendering camera is at the vehicle in every cab/chase view.
        static Vector3 FocusPoint(List<Camera> cams)
        {
            Camera cam = null;
            if (cams != null)
                for (int i = 0; i < cams.Count; i++)
                    if (cams[i] != null && cams[i].isActiveAndEnabled) { cam = cams[i]; break; }
            if (cam == null) cam = ViewCameraResolver.Resolve(null);
            return cam != null ? cam.transform.position
                : Active != null ? Active.transform.position : Vector3.zero;
        }

        bool Contains(Vector3 world)
        {
            if (map == null) return false;
            Vector3 l = transform.InverseTransformPoint(world);
            float ex = map.width * texelM, ez = map.height * texelM;
            return l.x >= originLocal.x && l.x <= originLocal.x + ex
                && l.z >= originLocal.y && l.z <= originLocal.y + ez;
        }

        /// <summary>Writes the globals (a few SetGlobal calls per frame, no allocation).</summary>
        public void Push()
        {
            if (map == null) { Shader.SetGlobalVector(k_Height, Vector4.zero); return; }
            float strength = 1f;
            bool far = true;
            if (QualityProfileApplier.HasCurrent)
            {
                strength = QualityProfileApplier.Current.worldSkyVisOff ? 0f : 1f;
                far = !QualityProfileApplier.Current.worldBakedSunOff;
            }

            Vector3 o = transform.TransformPoint(new Vector3(originLocal.x, heightBase, originLocal.y));
            float ex = map.width * texelM, ez = map.height * texelM;
            Shader.SetGlobalTexture(k_Map, map);
            Shader.SetGlobalVector(k_Rect, new Vector4(o.x, o.z, 1f / ex, 1f / ez));
            Shader.SetGlobalVector(k_Height, new Vector4(o.y, heightStep, texelM, Mathf.Clamp01(strength)));

            Vector2 w = Vector2.zero;
            var sun = RenderSettings.sun;
            if (sun != null && sun.isActiveAndEnabled && sun.intensity > 0f) w = SunWeights(-sun.transform.forward);
            Shader.SetGlobalVector(k_Sun, new Vector4(w.x, w.y, far && strength > 0f ? 1f : 0f, bounce));
        }
    }
}
