using Game.Core;
using UnityEngine;

namespace Game.Rendering
{
    /// <summary>
    /// World atmosphere and look globals of ADR 0080 (KamionAtmosphere.hlsl, Kamion/Sky): ground haze layer, cloud deck,
    /// wet-surface and lawn-variation parameters, and the tone toe of the tiers without post-processing. Pushed by
    /// <see cref="EnvironmentLighting"/> before every frame (follows floating-origin shifts, tier and preset switches and
    /// the cloud drift; a handful of SetGlobal calls, no allocation). Unset globals are 0 = off, so scenes without an
    /// EnvironmentLighting keep their look.
    /// </summary>
    public static class WorldAtmosphere
    {
        static Texture2D s_RuntimeCloudTexture;
        // ---- owner A/B overrides (launch args / visual QA -Rq; RenderOverrides): not defaults
        /// <summary>rq_look: -1 = the preset's toe; 0 = none (variant A), 1..4 = variants B..E.</summary>
        public static int LookVariant = -1;
        /// <summary>rq_wet: wetness 0..1 (null = the preset's).</summary>
        public static float? WetOverride;
        /// <summary>rq_clouds: -1 = flat dome, 0..2 = quality (null = the tier's).</summary>
        public static int? CloudOverride;
        /// <summary>rq_clearcover: clear cloud coverage ablation (null = preset).</summary>
        public static float? ClearCloudCoverOverride;
        /// <summary>rq_cloudvar: 0..N-1 explicit photographic clear-cloud variant (null = deterministic from seed, tile and time).</summary>
        public static int? CloudVariantOverride;
        /// <summary>rq_cloudmirror: explicit sun-meridian mirror of photographic clear clouds (null = deterministic).</summary>
        public static bool? CloudMirrorOverride;
        /// <summary>rq_cloudseed: deterministic seed for clear-cloud variant selection (0 = default).</summary>
        public static int CloudSeed;
        public static bool? HeadlampsOverride;
        /// <summary>rq_haze: false = uniform fog only (null = the tier's).</summary>
        public static bool? HazeOverride;
        /// <summary>rq_grassvar: lawn variation strength 0..1 (null = the preset's).</summary>
        public static float? GrassOverride;
        /// <summary>rq_hazegf (r11 A/B): ground haze layer factor (null = the preset's).</summary>
        public static float? HazeFactorOverride;
        /// <summary>rq_hazeh (r11 A/B): ground haze scale height in m (null = the preset's).</summary>
        public static float? HazeHeightOverride;
        /// <summary>rq_leafamb (r11 A/B): 0 = no sky light through the leaves and no leaf sheen (the r10 foliage ambient), null / 1 = on.</summary>
        public static float? LeafAmbientOverride;

        /// <summary>Contrast variants for the owner's decision (ADR 0080 §exposure): toe strength, half-point, pivot, EV bias.</summary>
        public static readonly Vector4[] LookVariants =
        {
            new Vector4(0f, 0.12f, 0.30f, 0f),        // A: D23 curve unchanged
            new Vector4(0.5f, 0.12f, 0.30f, 0f),      // B: moderate toe, 0.30 held
            new Vector4(0.7f, 0.15f, 0.35f, 0f),      // C: strong toe, 0.35 held
            new Vector4(0.8f, 0.30f, 0.50f, 0f),      // D: broad toe, 0.50 held (mid-tones down too)
            new Vector4(0.9f, 0.40f, 0.60f, 0f),      // E: ~gamma 1.45 about the sky value 0.60 (photo p10 / p50 match)
        };

        public static void ResolveLook(LightingPreset p, out float toe, out float toeP, out float pivot)
        {
            toe = p.lookToe; toeP = p.lookToeP; pivot = p.lookTonePivot;
            if (LookVariant >= 0 && LookVariant < LookVariants.Length)
            {
                var v = LookVariants[LookVariant];
                toe = v.x; toeP = v.y; pivot = v.z;
            }
        }

        /// <summary>
        /// r11: share of the ambient (sky + ground) radiance mirrored by leaf and needle surfaces (Kamion/Vegetation).
        /// A dielectric cuticle reflects ~4 % at normal incidence and more at grazing angles; part of that is already in
        /// the measured albedo textures. WORKING_VALUE, set so the crowns of the control cameras match the vegetation
        /// tones of the overcast reference photos (scripts/road-sky-metrics.py).
        /// </summary>
        public const float LeafSheen = 0.02f;

        static readonly int k_DimColourDesat = Shader.PropertyToID("_KamionDimColourDesaturation");
        static readonly int k_Haze = Shader.PropertyToID("_KamionHaze"), k_HazeColor = Shader.PropertyToID("_KamionHazeColor"),
            k_Tone = Shader.PropertyToID("_KamionTone"), k_Wet = Shader.PropertyToID("_KamionWet"),
            k_Cloud = Shader.PropertyToID("_KamionCloud"), k_CloudWind = Shader.PropertyToID("_KamionCloudWind"),
            k_CloudSun = Shader.PropertyToID("_KamionCloudSun"), k_CloudTex = Shader.PropertyToID("_KamionCloudTex"),
            k_ClearCloudCover = Shader.PropertyToID("_KamionClearCloudCover"),
            k_ClearSkySaturation = Shader.PropertyToID("_KamionClearSkySaturation"),
            k_SkyDisplay = Shader.PropertyToID("_KamionSkyDisplay"),
            k_ClearCloudPhoto = Shader.PropertyToID("_KamionClearCloudPhoto"),
            k_ClearCloudTex = Shader.PropertyToID("_KamionClearCloudTex"),
            k_ClearCloudRotation = Shader.PropertyToID("_KamionClearCloudRotation"),
            k_ClearCloudSourceLimits = Shader.PropertyToID("_KamionClearCloudSourceLimits"),
            k_LeafAmb = Shader.PropertyToID("_KamionLeafAmbient"),
            k_FarFade = Shader.PropertyToID("_KamionFarFade");

        /// <summary>ADR 0332: share of the main camera's far clip over which the terrain fog ramps to the horizon colour
        /// (stand-in for the land past the clip). WORKING_VALUE, chosen on the knyszyn-w edge cameras.</summary>
        public const float FarFadeShare = 0.25f;

        /// <summary>Uniform of the far-clip fade: x start, y 1 / length; zero (off) without a tier or far clip.</summary>
        public static Vector4 FarFade(float farClip) =>
            farClip > 1f ? new Vector4(farClip * (1f - FarFadeShare), 1f / (farClip * FarFadeShare), 0f, 0f) : Vector4.zero;

        /// <summary>Ground haze: extinction at height y = beta (1 + a exp(-(y - y0) / H)). Mirror of KamionFogTau.</summary>
        public static float FogTau(float beta, float a, float scaleHeightM, float y0, float cameraY, float pointY, float viewDepth)
        {
            float inv = 1f / Mathf.Max(scaleHeightM, 1f);
            float hc = Mathf.Max((cameraY - y0) * inv, -1f), hp = Mathf.Max((pointY - y0) * inv, -1f);
            float dh = hp - hc, ec = Mathf.Exp(-hc);
            float m = Mathf.Abs(dh) > 0.02f ? (ec - Mathf.Exp(-hp)) / dh : ec;
            return beta * Mathf.Max(viewDepth, 0f) * (1f + a * m);
        }

        /// <summary>Same presentation grade as the sky shader, also applied to fog so the horizon keeps one colour.
        /// This does not change the model's illuminance, SH, sun intensity or scene exposure.</summary>
        public static Color DisplaySkyFog(LightingPreset p, Color physical)
        {
            float gain = SkyDisplayGain(p), desaturation = Mathf.Clamp01(p.skyDisplayDesaturation);
            if (gain == 1f && desaturation == 0f) return physical;
            float y = physical.r*0.2126f+physical.g*0.7152f+physical.b*0.0722f;
            var display = Color.Lerp(physical, new Color(y, y, y, physical.a), desaturation)*gain;
            display.a = physical.a;
            return display;
        }

        // Zero is reserved for legacy serialized assets that predate this optional field.
        static float SkyDisplayGain(LightingPreset p) => p.skyDisplayGain > 0f ? Mathf.Clamp(p.skyDisplayGain, 0.001f, 1f) : 1f;

        internal static void ClearLook(bool clearRoadWetness = true)
        {
            Shader.SetGlobalVector(k_Tone, Vector4.zero);
            if (clearRoadWetness) RoadWetness.Set(0f);
        }

        public static void Push(EnvironmentLighting env, Color fogExposed)
        {
            var p = env.Active;
            if (p == null) { KamionHeadlamps.Reset(); ClearLook(env == EnvironmentLighting.Instance); return; }
            Shader.SetGlobalFloat(k_DimColourDesat,Mathf.Clamp01(p.dimColourDesaturation));   // ADR 0244: cached id
            bool hasTier = QualityProfileApplier.HasCurrent;
            var t = hasTier ? QualityProfileApplier.Current : default;
            // night-pc-s23: a tier may switch the beam on regardless of the preset (PC tiers, PcNightLighting); phones keep
            // the preset's opt-in (off in every preset).
            KamionHeadlamps.Push(env.Model, HeadlampsOverride ?? (p.projectedHeadlamps || (hasTier && t.projectedHeadlamps)),
                p.projectedHeadlampPeakCd, env.gameObject.scene);
            float skyGain = SkyDisplayGain(p), skyDesat = Mathf.Clamp01(p.skyDisplayDesaturation);
            Shader.SetGlobalVector(k_SkyDisplay, new Vector4(skyGain, skyDesat,
                skyGain < 1f || skyDesat > 0f ? 1f : 0f, 0f));

            // ---- haze
            bool layer = HazeOverride ?? !(hasTier && t.groundHazeOff);
            float beta = RenderSettings.fogDensity;
            float y0 = 0f;
            var gi = WorldSkyVisibility.Active;
            if (gi != null) y0 = gi.transform.TransformPoint(new Vector3(0f, gi.heightBase + 127f * gi.heightStep, 0f)).y;
            Shader.SetGlobalVector(k_Haze, new Vector4(beta, layer ? HazeFactorOverride ?? p.hazeGroundFactor : 0f,
                1f / Mathf.Max(HazeHeightOverride ?? p.hazeScaleHeightM, 1f), y0));
            // r11: diffuse sky light transmitted through the leaves (Kamion/Vegetation; per vertex, no fragment cost)
            float leaf = Mathf.Clamp01(LeafAmbientOverride ?? 1f);
            Shader.SetGlobalVector(k_LeafAmb, new Vector4(leaf, leaf * LeafSheen, 0f, 0f));
            Shader.SetGlobalVector(k_FarFade, FarFade(hasTier ? t.cameraFarClip : 0f));
            var displayFog = DisplaySkyFog(p, fogExposed);
            Shader.SetGlobalVector(k_HazeColor, new Vector4(Mathf.Min(displayFog.r, 1f), Mathf.Min(displayFog.g, 1f), Mathf.Min(displayFog.b, 1f), 1f));

            // ---- tone toe in the shaders: only where no grading LUT runs
            ResolveLook(p, out float toe, out float toeP, out float pivot);
            bool post = hasTier && t.postProcessing;
            Shader.SetGlobalVector(k_Tone, post ? new Vector4(0f, 0f, 0f, env.LookWhiteClipExposed)
                : toe <= 0f ? Vector4.zero : new Vector4(toe, toeP, LookGrading.ToeGain(toe, toeP, pivot) - 1f, 0f));

            // ---- wet surfaces, lawn variation
            float wetness = Mathf.Clamp01(WetOverride ?? p.wetness);
            // Only the current environment owns the contact wetness during scene transitions.
            if (env == EnvironmentLighting.Instance) RoadWetness.Set(wetness);
            Shader.SetGlobalVector(k_Wet, new Vector4(wetness, p.puddles, Mathf.Clamp01(GrassOverride ?? p.grassVariation), 0f));

            // ---- cloud deck
            int q = CloudOverride ?? (hasTier ? (t.cloudsOff ? -1 : t.cloudQuality) : 1);
            float contrast = q < 0 ? 0f : p.cloudContrast;
            // Clear clouds share the existing noise texture and sky pass. A zero coverage keeps the legacy dome.
            float clearCover = q < 0 ? 0f : Mathf.Clamp01(ClearCloudCoverOverride ?? p.clearCloudCover);
            Shader.SetGlobalFloat(k_ClearSkySaturation, Mathf.Clamp(p.clearSkySaturation, 1f, 4f));
            bool photo = clearCover > 0f && PhotographicClouds.VariantCount > 0;
            float photoCoverage = 1f;
            int cloudVar = 0;
            bool cloudMirror = false;
            float cloudYawDeg = 0f;
            Texture2D cloudTex = null;
            Vector3 cloudSourceSun = Vector3.zero;
            if (photo)
            {
                int? tilePhase = env.CloudTilePhase(out photoCoverage);
                if (CloudVariantOverride.HasValue && CloudMirrorOverride.HasValue) photoCoverage = 1f;
                PhotographicClouds.ResolveVariant(CloudSeed, env.CloudVariantSceneName, p.clockHour, p.sunAzimuthDeg,
                    out cloudVar, out cloudMirror, out cloudYawDeg, tilePhase);
                if (CloudVariantOverride.HasValue)
                {
                    int n = PhotographicClouds.VariantCount;
                    cloudVar = ((CloudVariantOverride.Value % n) + n) % n;
                }
                if (CloudMirrorOverride.HasValue) cloudMirror = CloudMirrorOverride.Value;
                photo = PhotographicClouds.TryGet(cloudVar, out cloudTex, out cloudSourceSun)
                     || PhotographicClouds.TryGet(0, out cloudTex, out cloudSourceSun);
            }
            Shader.SetGlobalFloat(k_ClearCloudCover, photo ? clearCover * photoCoverage : clearCover);
            Shader.SetGlobalFloat(k_ClearCloudPhoto, photo ? 1f : 0f);
            float sourceMinElevation = Mathf.Clamp(p.clearCloudSourceMinElevationDeg, 0f, 5f);
            Shader.SetGlobalVector(k_ClearCloudSourceLimits,
                new Vector4(0.5f + sourceMinElevation/180f, sourceMinElevation > 0f ? 1f : 0f, 0f, 0f));
            if (photo && cloudTex != null)
            {
                Shader.SetGlobalTexture(k_ClearCloudTex, cloudTex);
                if (Application.isPlaying && cloudTex != s_RuntimeCloudTexture)
                {
                    PhotographicClouds.ReleaseInactive(cloudTex);
                    s_RuntimeCloudTexture = cloudTex;
                }
                Vector3 sun = env.Model != null ? env.Model.SunDirection : Vector3.up;
                Shader.SetGlobalMatrix(k_ClearCloudRotation, PhotographicClouds.SourceMatrix(sun, cloudSourceSun, cloudMirror, cloudYawDeg));
            }
            Shader.SetGlobalVector(k_Cloud, new Vector4(contrast, Mathf.Max(q, 0), p.cloudScale, 5f));
            if (contrast > 0f || (clearCover > 0f && !photo))
            {
                Shader.SetGlobalTexture(k_CloudTex, CloudNoise.Texture);
                float time = Application.isPlaying ? Time.time : 0f;
                Vector2 o = p.cloudWind * (time * p.cloudScale);
                Shader.SetGlobalVector(k_CloudWind, new Vector4(o.x % 1f, o.y % 1f, (o.x * 1.7f) % 1f + 0.37f, (o.y * 1.7f) % 1f + 0.11f));
                Vector3 s = env.Model != null ? env.Model.SunDirection : Vector3.up;
                var az = new Vector2(s.x, s.z);
                az = az.sqrMagnitude > 1e-6f ? az.normalized : Vector2.right;
                Shader.SetGlobalVector(k_CloudSun, new Vector4(az.x, az.y, 1.6f, 0.035f));
            }
        }
    }

    /// <summary>CC0 photographic cloud opacity and self-shadowing (ADR 0108 + ADR 0332 agy-clouds-s24: multi-variant
    /// soft-edge maps with lazy per-variant loading and sun-meridian mirroring; 1 texture fetch, 0 extra GPU cost).</summary>
    public static class PhotographicClouds
    {
        [System.Serializable] sealed class VariantEntry { public string id; public Vector3 sunDirection = Vector3.zero; }
        [System.Serializable] sealed class Source { public Vector3 sunDirection = Vector3.zero; public VariantEntry[] variants; }
        static bool s_MetaLoaded;
        static string[] s_Ids;
        static Vector3[] s_Suns;
        static Texture2D[] s_Textures;
        static bool[] s_TexLoaded;

        public static void ResetCache()
        {
            s_MetaLoaded = false;
            s_Ids = null;
            s_Suns = null;
            s_Textures = null;
            s_TexLoaded = null;
        }

        static void EnsureMetadata()
        {
            if (s_MetaLoaded) return;
            s_MetaLoaded = true;
            var metadata = Resources.Load<TextAsset>("Sky/ClearCloudsSource");
            var source = metadata != null ? JsonUtility.FromJson<Source>(metadata.text) : null;
            if (source != null && source.variants != null && source.variants.Length > 0)
            {
                int n = source.variants.Length;
                s_Ids = new string[n];
                s_Suns = new Vector3[n];
                s_Textures = new Texture2D[n];
                s_TexLoaded = new bool[n];
                for (int i = 0; i < n; i++)
                {
                    s_Ids[i] = string.IsNullOrEmpty(source.variants[i].id) ? "T_ClearClouds" : source.variants[i].id;
                    s_Suns[i] = source.variants[i].sunDirection.normalized;
                }
            }
            else if (source != null && source.sunDirection.sqrMagnitude >= 0.9f)
            {
                s_Ids = new[] { "T_ClearClouds" };
                s_Suns = new[] { source.sunDirection.normalized };
                s_Textures = new Texture2D[1];
                s_TexLoaded = new bool[1];
            }
            else
            {
                s_Ids = System.Array.Empty<string>();
                s_Suns = System.Array.Empty<Vector3>();
                s_Textures = System.Array.Empty<Texture2D>();
                s_TexLoaded = System.Array.Empty<bool>();
                Debug.LogWarning("[SKY_CLOUDS] Missing photographic cloud map/source axis; using the procedural diagnostic fallback.");
            }
        }

        public static int VariantCount
        {
            get { EnsureMetadata(); return s_Ids != null ? s_Ids.Length : 0; }
        }

        /// <summary>Align azimuth first, then elevation. A single minimum-angle rotation between suns can roll
        /// the entire sky by tens of degrees when their azimuths differ, despite similar sun altitudes.</summary>
        public static Quaternion SourceRotation(Vector3 sun, Vector3 sourceSun)
        {
            float azimuth = Mathf.Atan2(sun.x, sun.z) * Mathf.Rad2Deg;
            float sourceAzimuth = Mathf.Atan2(sourceSun.x, sourceSun.z) * Mathf.Rad2Deg;
            var yaw = Quaternion.AngleAxis(sourceAzimuth - azimuth, Vector3.up);
            return Quaternion.FromToRotation(yaw * sun, sourceSun) * yaw;
        }

        /// <summary>Full 3x3 alignment matrix with optional sun-meridian reflection (preserves exact sun alignment and
        /// horizon level: doubles distinct cloud layouts per HDRI at zero GPU cost) and optional small yaw offset.</summary>
        public static Matrix4x4 SourceMatrix(Vector3 sun, Vector3 sourceSun, bool mirrorAcrossSun, float yawOffsetDeg = 0f)
        {
            var rot = SourceRotation(sun, sourceSun);
            if (Mathf.Abs(yawOffsetDeg) > 1e-3f)
                rot = rot * Quaternion.AngleAxis(yawOffsetDeg, Vector3.up);
            var m = Matrix4x4.Rotate(rot);
            if (mirrorAcrossSun)
            {
                Vector3 right = Vector3.Cross(Vector3.up, sourceSun);
                if (right.sqrMagnitude > 1e-6f)
                {
                    right.Normalize();
                    var r = Matrix4x4.identity;
                    r.m00 = 1f - 2f * right.x * right.x; r.m01 = -2f * right.x * right.y;      r.m02 = -2f * right.x * right.z;
                    r.m10 = -2f * right.y * right.x;      r.m11 = 1f - 2f * right.y * right.y; r.m12 = -2f * right.y * right.z;
                    r.m20 = -2f * right.z * right.x;      r.m21 = -2f * right.z * right.y;      r.m22 = 1f - 2f * right.z * right.z;
                    m = r * m;
                }
            }
            return m;
        }

        /// <summary>Cloud phase on the 2048 m EPSG:2180 lattice (ADR 0235). Neighbor phases differ by 1 or 2
        /// on an edge and by 1 or 3 on a corner, independent of the floating origin.</summary>
        public static int TilePhase(double east, double north)
        {
            const double tileM = 2048.0;
            return (int)System.Math.Floor(east / tileM) + 2 * (int)System.Math.Floor(north / tileM);
        }

        /// <summary>Deterministic variant + meridian-mirror selection. The seed, hour and sun azimuth rotate the whole
        /// lattice through the same layouts. Scenes without a world region keep the canonical scene-name selection.</summary>
        public static void ResolveVariant(int seed, string sceneName, float clockHour, float sunAzimuthDeg,
            out int variantIndex, out bool mirror, out float yawOffsetDeg, int? tilePhase = null)
        {
            int count = Mathf.Max(VariantCount, 1);
            string canonical = tilePhase.HasValue ? string.Empty : CanonicalSceneName(sceneName);
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)seed) * 16777619u;
                for (int i = 0; i < canonical.Length; i++)
                    h = (h ^ canonical[i]) * 16777619u;
                h = (h ^ (uint)Mathf.FloorToInt(clockHour)) * 16777619u;
                h = (h ^ (uint)Mathf.RoundToInt(sunAzimuthDeg / 15f)) * 16777619u;
                h ^= h >> 16;
                h *= 2246822519u;
                h ^= h >> 13;
                int period = 2 * count;
                int layout = (int)(h % (uint)period);
                if (tilePhase.HasValue)
                    layout = ((layout + tilePhase.Value % period) + period) % period;
                variantIndex = layout % count;
                mirror = layout >= count;
            }
            yawOffsetDeg = 0f;
        }

        internal static string CanonicalSceneName(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;
            if (name.EndsWith("_Tile", System.StringComparison.Ordinal)) name = name.Substring(0, name.Length - 5);
            if (name.EndsWith("_High", System.StringComparison.Ordinal)) name = name.Substring(0, name.Length - 5);
            else if (name.EndsWith("_Low", System.StringComparison.Ordinal)) name = name.Substring(0, name.Length - 4);
            return name;
        }

        public static bool TryGet(out Texture2D texture, out Vector3 sunDirection) => TryGet(0, out texture, out sunDirection);

        internal static void ReleaseInactive(Texture2D active)
        {
            for (int i = 0; i < s_Textures.Length; i++)
            {
                if (s_Textures[i] == null || s_Textures[i] == active) continue;
                Resources.UnloadAsset(s_Textures[i]);
                s_Textures[i] = null;
                s_TexLoaded[i] = false;
            }
        }

        public static bool TryGet(int variantIndex, out Texture2D texture, out Vector3 sunDirection)
        {
            EnsureMetadata();
            if (s_Ids == null || s_Ids.Length == 0)
            {
                texture = null;
                sunDirection = Vector3.zero;
                return false;
            }
            int idx = ((variantIndex % s_Ids.Length) + s_Ids.Length) % s_Ids.Length;
            if (!s_TexLoaded[idx])
            {
                s_TexLoaded[idx] = true;
                s_Textures[idx] = Resources.Load<Texture2D>("Sky/" + s_Ids[idx]);
                if (s_Textures[idx] == null || s_Suns[idx].sqrMagnitude < 0.9f)
                {
                    s_Textures[idx] = null;
                    Debug.LogWarning($"[SKY_CLOUDS] Missing photographic cloud variant '{s_Ids[idx]}' / source axis.");
                }
            }
            texture = s_Textures[idx];
            sunDirection = s_Suns[idx];
            return texture != null;
        }
    }

    /// <summary>
    /// Tileable cloud noise for the sky's cloud deck (ADR 0080), generated once in memory (256², RGBA32 linear, mips):
    /// R billows (period 4, 4 octaves), G medium (period 5, 4 octaves), B fine detail (period 16, 3 octaves),
    /// A large sheets (period 2, 3 octaves). Every channel is stretched to mean 0.5 and 2.2 sigma of range, so the deck
    /// modulation has mean 1. Deterministic (fixed seeds): the same sky on every device and in every QA render.
    /// </summary>
    public static class CloudNoise
    {
        public const int Size = 256;
        static Texture2D s_Tex;

        public static Texture2D Texture
        {
            get
            {
                if (s_Tex == null) s_Tex = Build();
                return s_Tex;
            }
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 362437);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        // Periodic value noise (quintic fade), period in cells.
        static float Value(float x, float y, int period, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
            fy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
            int x0 = ((xi % period) + period) % period, y0 = ((yi % period) + period) % period;
            int x1 = (x0 + 1) % period, y1 = (y0 + 1) % period;
            float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed), c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        public static float Fbm(float u, float v, int period, int octaves, int seed)
        {
            float sum = 0f, amp = 1f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += amp * Value(u * period, v * period, period, seed + o * 17);
                norm += amp;
                amp *= 0.5f;
                period *= 2;
            }
            return sum / norm;
        }

        static Texture2D Build()
        {
            int n = Size;
            var ch = new float[4][];
            int[] period = { 4, 5, 16, 2 }, oct = { 4, 4, 3, 3 }, seed = { 11, 53, 97, 151 };
            for (int c = 0; c < 4; c++)
            {
                var a = new float[n * n];
                double mean = 0, sq = 0;
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float f = Fbm((x + 0.5f) / n, (y + 0.5f) / n, period[c], oct[c], seed[c]);
                    a[y * n + x] = f; mean += f; sq += f * f;
                }
                mean /= a.Length;
                float sigma = Mathf.Sqrt(Mathf.Max((float)(sq / a.Length - mean * mean), 1e-8f));
                for (int i = 0; i < a.Length; i++) a[i] = Mathf.Clamp01(0.5f + (a[i] - (float)mean) / (4.4f * sigma));
                ch[c] = a;
            }
            var px = new Color32[n * n];
            for (int i = 0; i < px.Length; i++)
                px[i] = new Color32((byte)(ch[0][i] * 255f + 0.5f), (byte)(ch[1][i] * 255f + 0.5f), (byte)(ch[2][i] * 255f + 0.5f), (byte)(ch[3][i] * 255f + 0.5f));
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, true)
            { name = "KamionCloudNoise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.DontSave };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }
    }
}
