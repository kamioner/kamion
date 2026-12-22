using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Rendering
{
    /// <summary>
    /// Street lamps at dusk (review r4 L3). The world registers its lamp-glass materials and the lamp head positions
    /// (WorldInstances); this class
    /// - writes the lamp luminance into the glass materials (Kamion/World Surface _Emission, cd/m²) and the global switch
    ///   _KamionStreetLamps from the sun elevation (Polish municipal lighting runs on astronomical clocks / twilight
    ///   switches: ADR 0199 fade from −2° to −3.5° sun elevation, see <see cref="SwitchOnStartDeg"/>);
    /// - on tiers with <see cref="QualityProfile.Tier.streetLights"/> > 0 keeps that many real spotlights at the lamp
    ///   heads nearest to the camera (re-chosen 4× a second, no allocation); these light URP Lit props, with a rendering
    ///   layer exclusion for arched galvanised steel. World and truck shaders draw the analytic pools below;
    /// - ADR 0062 (review r8 N-20), every tier with <see cref="QualityProfile.Tier.lampPools"/> > 0: the heads nearest to a
    ///   focus 30 m ahead of the camera go to the world shader as a global array (_KamionLampPos, xyz + fade weight) and
    ///   Kamion/World Surface adds their inverse-square light with a full-cutoff luminaire shape (constant to 60° from the
    ///   nadir, zero at 75°) - the pools on the road at no light / shadow / per-object cost (Low has no point lights).
    ///   A lamp near the edge of the chosen set fades out over the last 25 % of the distance to the first lamp left out,
    ///   so re-choosing does not pop.
    /// - ADR 0191: each pool is one luminaire (not one column): its position on the arm, the arm direction and LED / sodium
    ///   come from the lamp prototypes (WorldInstances, <see cref="StreetLampOptics.LuminairesFromGlass"/>), and the shader
    ///   draws the asymmetric road-luminaire footprint of <see cref="StreetLampOptics"/> (long along the road, short
    ///   behind the column) instead of a round 60° disc; sodium luminaires tint their pool. Tiers with
    ///   <see cref="QualityProfile.Tier.lampPoolSpecular"/> add the GGX highlight of each lamp (the streak on asphalt).
    /// Photometry (WORKING_VALUE, typical LED road luminaire 8–12 klm): lens luminance 2·10⁵ cd/m² (clips to white, as on a
    /// phone), downward intensity ~2500 cd → Unity intensity = I·k/π in exposed units, range 30 m. Sodium (old
    /// luminaires, "_sodium" materials) 2000 K tint.
    /// </summary>
    [ExecuteAlways]
    public sealed class StreetLamps : MonoBehaviour
    {
        public const float LensLuminance = 2.0e5f;
        public const float DownIntensityCd = 2500f;
        // Arched galvanised steel is lit by the sun, without the fixture's shadowless street spots.
        public const uint ArchedLampSteelRenderingLayer = 1u << 1;
        static readonly Color k_LedDefault = new Color(1f, 0.93f, 0.82f), k_Sodium = new Color(1f, 0.62f, 0.25f);
        static Color k_Led = k_LedDefault;

        /// <summary>LED luminaire colour in use (linear Rec.709, max channel 1): the default, or a region's (ADR 0216).</summary>
        public static Color LedColour => k_Led;
        public static Color DefaultLedColour => k_LedDefault;

        /// <summary>
        /// ADR 0216: LED colour of the loaded region (EnvironmentLighting.Apply; alpha 0 = the default). Sodium luminaires keep
        /// their colour (SodiumLightColor = k_Led x SodiumTintRatio does not depend on k_Led). Re-tints the registered LED lenses.
        /// </summary>
        public static void SetLedColour(Color c)
        {
            Color led = c.a > 0f ? new Color(c.r, c.g, c.b, 1f) : k_LedDefault;
            if (led == k_Led) return;
            k_Led = led;
            foreach (var m in s_Glass)
                if (m != null && !m.name.Contains("sodium")) m.SetVector(k_Emission, new Vector4(led.r * LensLuminance, led.g * LensLuminance, led.b * LensLuminance, 0f));
            LampGlare.Invalidate();   // halo vertex colours are baked per head
        }

        static readonly List<Material> s_Glass = new List<Material>();
        sealed class HeadSource
        {
            public readonly Transform Root;
            public Vector3[] Heads;
            public Vector4[] Axes;
            public int Count;
            public Vector3 Origin;

            public HeadSource(Transform root) => Root = root;
        }

        static readonly Dictionary<Behaviour, HeadSource> s_HeadSources = new Dictionary<Behaviour, HeadSource>();
        static Vector3[] s_Heads = System.Array.Empty<Vector3>();
        static Vector4[] s_Axes = System.Array.Empty<Vector4>();
        static int s_HeadCount, s_ActiveSpots;
        static bool s_HeadsDirty;
        static float s_On, s_FarFloorLux = NightFloorFarClearLux;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_HeadSources.Clear();
            s_Heads = System.Array.Empty<Vector3>();
            s_Axes = System.Array.Empty<Vector4>();
            s_HeadCount = 0;
            s_ActiveSpots = 0;
            s_HeadsDirty = false;
            s_On = 0f;
            s_FarFloorLux = NightFloorFarClearLux;
            PoolCount = 0;
        }
        static readonly int k_On = Shader.PropertyToID("_KamionStreetLamps"), k_LightsOn = Shader.PropertyToID("_KamionLampLights"),
            k_Emission = Shader.PropertyToID("_Emission"), k_PoolPos = Shader.PropertyToID("_KamionLampPos"),
            k_PoolCount = Shader.PropertyToID("_KamionLampCount"), k_PoolColor = Shader.PropertyToID("_KamionLampColor"),
            k_PoolAxis = Shader.PropertyToID("_KamionLampAxis"), k_PoolSodium = Shader.PropertyToID("_KamionLampSodium"),
            k_PoolSpec = Shader.PropertyToID("_KamionLampSpec"), k_PoolFloor = Shader.PropertyToID("_KamionLampFloor");
        /// <summary>
        /// s20 night-int (review 0191 P1-2, Mapillary night frames: the carriageway between columns is never black): horizontal
        /// illuminance near lamps from everything the analytic set leaves out - the lamps beyond the N nearest, light
        /// reflected by façades and paving, and the urban sky glow. ~2.5 % of the nadir of a 2500 cd lamp at 8 m (39 lx),
        /// under the EN 13201 minimum of a lit road (Uo 0.35-0.4 of ~10-15 lx average). WORKING_VALUE.
        /// </summary>
        public const float NightFloorLux = 1.0f;
        /// <summary>s20 night-int: the night floor fades to zero this far (horizontal, m) from the nearest chosen luminaire. WORKING_VALUE.</summary>
        public const float NightFloorReachM = 45f;
        /// <summary>
        /// ADR 0199 (review s20 cloud M60 §6, #57 review: between lamps and beyond lit streets it is never black - urban sky
        /// glow): floor beyond <see cref="NightFloorReachM"/> instead of 0, clear sky / overcast (clouds reflect the city
        /// light back), lerp by the preset's cloud cover. ESTIMATED (order of magnitude), WORKING_VALUE.
        /// </summary>
        public const float NightFloorFarClearLux = 0.03f, NightFloorFarOvercastLux = 0.2f;
        /// <summary>
        /// ADR 0199: the lamps switch on between these sun elevations (linear fade). Photos (research/cloud/p17-dusk-lighting,
        /// review s20 cloud M60 §6): already on at −3.1° (C60-083), −3.7°, −4.1°, −5.4°; one arterial still off at −3.3°
        /// (P17-103); Augustów switches ~10 min after sunset (≈ −1.5…−2.3°). Białystok's switching rule (clock / lux
        /// threshold) UNVERIFIED. WORKING_VALUE.
        /// </summary>
        public const float SwitchOnStartDeg = -2f, SwitchOnFullDeg = -3.5f;
        /// <summary>
        /// s20 night-int (review 0191 P1-4): the High / Ultra lights are spots pointing down with the luminaire's cut-off
        /// (outer cone 150° = 75° from the nadir) instead of spheres - a sphere at the lens lit the arm and housing above it
        /// from 0.1-0.5 m ("neon" arms) and nearby thujas from the side. Inner cone = soft edge. A road luminaire's spot is
        /// tilted <see cref="SpotTiltDeg"/> toward the carriageway (its arm direction), so the cone matches the asymmetric
        /// pool of <see cref="StreetLampOptics"/>: ~50° from the nadir behind the column (pool tail ends at ~46°), ~68°
        /// along the road (pool ~67°, tail 74°). WORKING_VALUE.
        /// </summary>
        public const float SpotOuterDeg = 140f, SpotInnerDeg = 100f, SpotTiltDeg = 20f;
        /// <summary>Upper limit of the analytic pools (size of the shader array). night-pc-s23: 16 (PC tiers send 8-16;
        /// phones 4-8, the shader loop stops at the count).</summary>
        public const int MaxPools = 16;
        /// <summary>The pool focus sits this far ahead of the camera (horizontal), where the visible road is.</summary>
        public const float PoolFocusAheadM = 30f;
        /// <summary>night-pc-s23: with more than 8 pools the focus moves ahead in proportion (16 pools: 60 m), so the extra
        /// luminaires extend the lit road ahead instead of lighting the road behind the camera. ≤ 8 pools: 30 m as before.</summary>
        public static float PoolFocusAhead(int pools) => PoolFocusAheadM * Mathf.Max(1f, pools / 8f);
        static readonly Vector4[] s_PoolPos = new Vector4[MaxPools];
        static readonly Vector4[] s_PoolAxis = new Vector4[MaxPools];
        /// <summary>Number of analytic pools sent to the world shader in the last refresh (diagnostics / tests).</summary>
        public static int PoolCount { get; private set; }
        /// <summary>The pool array of the last refresh (xyz head, w fade weight); read-only use.</summary>
        public static Vector4[] PoolPositions => s_PoolPos;
        /// <summary>ADR 0191: the pool axes of the last refresh (arm x, arm z, sodium 0/1, road optic 0/1); read-only use.</summary>
        public static Vector4[] PoolAxes => s_PoolAxis;
        /// <summary>
        /// ADR 0191: sodium tint relative to the LED pool colour at equal luminance (Rec.709 Y) - the intensity in cd is
        /// photometric, so a sodium pool is as bright as an LED one, only orange. Applied per pool in the shader.
        /// </summary>
        public static Color SodiumTintRatio
        {
            get
            {
                float yl = 0.2126f * k_Led.r + 0.7152f * k_Led.g + 0.0722f * k_Led.b;
                float ys = 0.2126f * k_Sodium.r + 0.7152f * k_Sodium.g + 0.0722f * k_Sodium.b;
                float k = yl / ys;
                return new Color(k_Sodium.r * k / k_Led.r, k_Sodium.g * k / k_Led.g, k_Sodium.b * k / k_Led.b, 0f);
            }
        }

        /// <summary>0..1: lamps on (from the sun elevation of the active lighting preset).</summary>
        public static float On => s_On;

        public static string Diagnostics => $"lamps on {s_On:F2}, glass materials {s_Glass.Count}, heads {s_HeadCount}, pools {PoolCount}, spots {s_ActiveSpots}";

        /// <summary>ADR 0191: the chosen pools (head xyz, weight | arm x z, sodium, road optic) for QA logs. Allocates.</summary>
        public static string PoolDiagnostics
        {
            get
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < PoolCount; i++)
                {
                    Vector4 p = s_PoolPos[i], a = s_PoolAxis[i];
                    sb.Append(System.FormattableString.Invariant($"[{p.x:F1} {p.y:F1} {p.z:F1} w{p.w:F2} | {a.x:F2} {a.y:F2} s{a.z:F0} r{a.w:F0}] "));
                }
                return sb.ToString();
            }
        }

        public static bool IsLampGlass(Material m) => m != null && m.name.StartsWith("M_lamp_glass");

        /// <summary>Called by the world for each lamp-glass material copy it draws with.</summary>
        public static void RegisterGlass(Material m)
        {
            if (m == null || s_Glass.Contains(m)) return;
            s_Glass.Add(m);
            bool sodium = m.name.Contains("sodium");
            Color c = (sodium ? k_Sodium : k_Led) * LensLuminance;
            m.SetVector(k_Emission, new Vector4(c.r, c.g, c.b, 0f));
            // tools/worldgen/streetscape/props.py lamp(): the glass quad's normal points up (into the housing), so it is
            // back-face culled from the street. Drawn double-sided until the generator flips it (world-builder).
            m.SetFloat("_Cull", 0f);
        }

        public static void UnregisterGlass(Material m) => s_Glass.Remove(m);

        /// <summary>
        /// Register or replace one tile's borrowed, region-local head array and ADR 0191 axes.
        /// The streaming root translates on rebase. Remove the registration when its source is disabled.
        /// </summary>
        public static void SetHeads(Behaviour source, Vector3[] heads, Vector4[] axes, int count)
        {
            count = Mathf.Clamp(count, 0, heads?.Length ?? 0);
            if (count == 0)
            {
                RemoveHeads(source);
                return;
            }
            if (!s_HeadSources.TryGetValue(source, out var entry))
                s_HeadSources.Add(source, entry = new HeadSource(source.transform));
            entry.Heads = heads;
            entry.Axes = axes;
            entry.Count = count;
            s_HeadsDirty = true;
        }

        public static void RemoveHeads(Behaviour source)
        {
            if (s_HeadSources.Remove(source)) s_HeadsDirty = true;
        }

        // Check tile origins before choosing lights, including on frames between the normal 4 Hz selections.
        // Rebuild the shared world-space snapshot only on registration changes or movement of a tile.
        static bool SyncHeads()
        {
            if (!s_HeadsDirty)
            {
                foreach (var source in s_HeadSources.Values)
                {
                    if (source.Origin.Equals(source.Root.position)) continue;
                    s_HeadsDirty = true;
                    break;
                }
                if (!s_HeadsDirty) return false;
            }

            int count = 0;
            foreach (var source in s_HeadSources.Values) count += source.Count;
            if (s_Heads.Length < count)
            {
                s_Heads = new Vector3[count];
                s_Axes = new Vector4[count];
            }
            int i = 0;
            foreach (var entry in s_HeadSources.Values)
            {
                entry.Origin = entry.Root.position;
                int axesCount = entry.Axes?.Length ?? 0;
                for (int h = 0; h < entry.Count; h++, i++)
                {
                    s_Heads[i] = entry.Heads[h] + entry.Origin;
                    s_Axes[i] = h < axesCount ? entry.Axes[h] : Vector4.zero;
                }
            }
            s_HeadCount = count;
            s_HeadsDirty = false;
            LampGlare.Invalidate();
            return true;
        }

        /// <summary>ADR 0199: 0..1 switch-on of the street lamps at a sun elevation (degrees).</summary>
        public static float SwitchOn(float elevationDeg) => Mathf.Clamp01(Mathf.InverseLerp(SwitchOnStartDeg, SwitchOnFullDeg, elevationDeg));

        /// <summary>ADR 0199: night floor beyond <see cref="NightFloorReachM"/> for a cloud cover 0..1 (lx).</summary>
        public static float FarFloorLux(float overcast) => Mathf.Lerp(NightFloorFarClearLux, NightFloorFarOvercastLux, Mathf.Clamp01(overcast));

        /// <summary>ADR 0199: far night floor of the last <see cref="SetSunElevation"/> as a share of the near floor
        /// (the value sent in _KamionLampColor.w).</summary>
        public static float FarFloorShare => s_FarFloorLux / NightFloorLux;

        /// <summary>EnvironmentLighting: lamps follow the sun elevation; the far floor follows the cloud cover.</summary>
        public static void SetSunElevation(float elevationDeg, float overcast = 0f)
        {
            s_On = SwitchOn(elevationDeg);
            s_FarFloorLux = FarFloorLux(overcast);
            Shader.SetGlobalFloat(k_On, s_On);
        }

        // ---------------------------------------------------------------- point lights near the camera
        Light[] m_Lights = new Light[0];
        int[] m_Pick = new int[0];
        float m_NextPick;
        public Camera viewCamera;

        void OnDisable()
        {
            foreach (var l in m_Lights) if (l != null) { if (Application.isPlaying) Destroy(l.gameObject); else DestroyImmediate(l.gameObject); }
            m_Lights = new Light[0];
            LampGlare.Dispose();
            s_ActiveSpots = 0;
            Shader.SetGlobalFloat(k_LightsOn, 0f);
            PoolCount = 0;
            Shader.SetGlobalFloat(k_PoolCount, 0f);
            Shader.SetGlobalVector(k_PoolFloor, Vector4.zero);
        }

        void LateUpdate()
        {
            if (!SyncHeads() && Time.unscaledTime < m_NextPick) return;
            m_NextPick = Time.unscaledTime + 0.25f;
            RefreshLightSelection(ViewCameraResolver.Resolve(viewCamera));   // not Camera.main: null under qacam (ADR 0044 r9)
        }

        /// <summary>Re-chooses the nearest lamps for the spots and analytic pools (visual QA calls it per camera).</summary>
        public void RefreshLights(Camera cam)
        {
            SyncHeads();
            RefreshLightSelection(cam);
        }

        void RefreshLightSelection(Camera cam)
        {
            int want = QualityProfileApplier.HasCurrent ? QualityProfileApplier.Current.streetLights : 0;
            if (s_On <= 0f || cam == null || s_HeadCount == 0) want = 0;
            if (m_Lights.Length != (QualityProfileApplier.HasCurrent ? QualityProfileApplier.Current.streetLights : 0)) Rebuild();
            var env = EnvironmentLighting.Instance;
            float k = env != null && env.Model != null ? env.Model.Exposure : 0f;
            int n = Mathf.Min(Mathf.Min(want, m_Lights.Length), s_HeadCount);
            if (n > 0) PickNearest(cam.transform.position, n);
            s_ActiveSpots = 0;
            for (int i = 0; i < m_Lights.Length; i++)
            {
                var l = m_Lights[i];
                bool use = i < n && m_Pick[i] >= 0;
                l.enabled = use;
                if (!use) continue;
                s_ActiveSpots++;
                int hi = m_Pick[i];
                l.transform.position = s_Heads[hi];
                Vector4 ax = s_Axes[hi];
                l.color = ax.z > 0.5f ? SodiumLightColor : k_Led;
                Vector3 dir = Vector3.down;
                if (ax.w > 0.5f)
                {
                    float t = SpotTiltDeg * Mathf.Deg2Rad;
                    dir = new Vector3(ax.x * Mathf.Sin(t), -Mathf.Cos(t), ax.y * Mathf.Sin(t));
                }
                l.transform.rotation = Quaternion.LookRotation(dir, Mathf.Abs(dir.z) < 0.9f ? Vector3.forward : Vector3.right);
                l.intensity = DownIntensityCd * k / Mathf.PI * s_On;
            }
            Shader.SetGlobalFloat(k_LightsOn, s_ActiveSpots > 0 ? 1f : 0f);
            RefreshPools(cam, k);
            LampGlare.Sync(s_Heads, s_Axes, s_HeadCount, s_On, k, k_Led, SodiumLightColor);   // ADR 0192 lens glare, s20: colour per luminaire
        }

        /// <summary>ADR 0062: analytic pools on the world surfaces (all tiers with lampPools > 0).</summary>
        void RefreshPools(Camera cam, float exposure)
        {
            int want = QualityProfileApplier.HasCurrent ? Mathf.Min(QualityProfileApplier.Current.lampPools, MaxPools) : 0;
            bool spec = QualityProfileApplier.HasCurrent && QualityProfileApplier.Current.lampPoolSpecular;
            // night-pc-s23: the tier flag also gates the headlamp highlight, so it is sent on unlit roads too.
            Shader.SetGlobalFloat(k_PoolSpec, spec ? 1f : 0f);
            if (s_On <= 0f || cam == null || s_HeadCount == 0 || want <= 0)
            {
                PoolCount = 0;
                Shader.SetGlobalFloat(k_PoolCount, 0f);
                Shader.SetGlobalVector(k_PoolFloor, Vector4.zero);
                return;
            }
            Vector3 fwd = cam.transform.forward; fwd.y = 0f;
            Vector3 focus = cam.transform.position + (fwd.sqrMagnitude > 1e-6f ? fwd.normalized * PoolFocusAhead(want) : Vector3.zero);
            // n + 1 nearest: the first lamp left out sets the fade-out distance of the chosen ones.
            int n = Mathf.Min(want + 1, s_HeadCount);
            EnsurePick(n);
            PickNearest(focus, n);
            int used = Mathf.Min(want, n);
            float edge = n > want ? Mathf.Sqrt(m_Dist[want]) : float.MaxValue;
            for (int i = 0; i < MaxPools; i++)
            {
                if (i >= used || m_Pick[i] < 0) { s_PoolPos[i] = Vector4.zero; s_PoolAxis[i] = Vector4.zero; continue; }
                Vector3 h = s_Heads[m_Pick[i]];
                s_PoolAxis[i] = s_Axes[m_Pick[i]];
                float d = Mathf.Sqrt(m_Dist[i]);
                float w = edge < float.MaxValue ? Mathf.Clamp01((edge - d) / (0.25f * edge)) : 1f;
                s_PoolPos[i] = new Vector4(h.x, h.y, h.z, w);
            }
            PoolCount = used;
            Shader.SetGlobalVectorArray(k_PoolPos, s_PoolPos);
            Shader.SetGlobalVectorArray(k_PoolAxis, s_PoolAxis);
            Shader.SetGlobalVector(k_PoolSodium, SodiumTintRatio);
            Shader.SetGlobalFloat(k_PoolCount, used);
            // Same photometry as the point lights: E = I cos / d², Unity display units I·k/π (Lambert without 1/π).
            Color c = k_Led * (DownIntensityCd * exposure / Mathf.PI * s_On);
            // w (ADR 0199): far night floor as a share of the near floor (KamionLampFloor in KamionLampPools.hlsl).
            Shader.SetGlobalVector(k_PoolColor, new Vector4(c.r, c.g, c.b, s_FarFloorLux / NightFloorLux));
            bool floorOff = QualityProfileApplier.HasCurrent && QualityProfileApplier.Current.lampFloorOff;
            Color f = k_Led * (floorOff ? 0f : NightFloorLux * exposure / Mathf.PI * s_On);
            Shader.SetGlobalVector(k_PoolFloor, new Vector4(f.r, f.g, f.b, NightFloorReachM));
        }

        /// <summary>s20 night-int: colour of a sodium luminaire's light at the LED luminance (pools use the same ratio).</summary>
        public static Color SodiumLightColor
        {
            get { var r = SodiumTintRatio; return new Color(k_Led.r * r.r, k_Led.g * r.g, k_Led.b * r.b, 1f); }
        }

        void EnsurePick(int n)
        {
            if (m_Pick.Length < n) { m_Pick = new int[n]; m_Dist = new float[n]; }
        }

        void Rebuild()
        {
            OnDisable();
            int count = QualityProfileApplier.HasCurrent ? QualityProfileApplier.Current.streetLights : 0;
            m_Lights = new Light[count];
            EnsurePick(Mathf.Max(count, MaxPools + 1));
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("StreetLampLight " + i) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = SpotOuterDeg;
                l.innerSpotAngle = SpotInnerDeg;
                go.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                l.range = 30f;
                l.color = k_Led;
                l.shadows = LightShadows.None;
                var lightData = l.GetUniversalAdditionalLightData();
                lightData.renderingLayers = (uint)lightData.renderingLayers & ~ArchedLampSteelRenderingLayer;
                l.renderMode = LightRenderMode.ForcePixel;
                l.enabled = false;
                m_Lights[i] = l;
            }
        }

        void PickNearest(Vector3 p, int n)
        {
            for (int i = 0; i < m_Pick.Length; i++) m_Pick[i] = -1;
            // Small n (≤ 9): insertion into a fixed list, O(lamps · n), no allocation beyond the first call.
            if (m_Dist.Length != m_Pick.Length) m_Dist = new float[m_Pick.Length];
            for (int i = 0; i < n; i++) m_Dist[i] = float.MaxValue;
            for (int h = 0; h < s_HeadCount; h++)
            {
                float d = (s_Heads[h] - p).sqrMagnitude;
                if (d >= m_Dist[n - 1]) continue;
                int j = n - 1;
                while (j > 0 && m_Dist[j - 1] > d) { m_Dist[j] = m_Dist[j - 1]; m_Pick[j] = m_Pick[j - 1]; j--; }
                m_Dist[j] = d; m_Pick[j] = h;
            }
        }
        float[] m_Dist = new float[0];
    }
}
