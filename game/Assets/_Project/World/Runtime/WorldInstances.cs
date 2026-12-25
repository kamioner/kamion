using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Game.Core;
using Game.Rendering;

namespace Game.World
{
    /// <summary>
    /// GPU-instanced point content of a region (street props, signs, signals, trees + impostors) from
    /// instances_*.json, baked by the importer into <see cref="WorldInstanceSet"/> (ADR 0012).
    ///
    /// Why Graphics.RenderMeshInstanced and not the GPU Resident Drawer: GRD needs a GameObject + MeshRenderer per
    /// instance (≈ 112 000 trees in tile C alone), Forward+ and compute; on a 4 GB Mali-G57 phone the GameObject memory
    /// and the per-object CPU cost defeat the purpose. Here: instances live in flat arrays sorted by 64 m cell and
    /// prototype; per camera the cells are frustum-culled, a whole run takes one LOD when the cell lies inside one LOD
    /// band (else per-instance distance), matrices are copied into 1023-entry batches and drawn with
    /// RenderMeshInstanced (one draw per submesh per batch). No GC allocation per frame.
    ///
    /// Distances scale with QualitySettings.lodBias (the tier's LOD bias, QualityProfile). Draws are issued from
    /// RenderPipelineManager.beginCameraRendering for that camera only (mirrors and the reversing camera get their own,
    /// shorter cull), in edit mode too so visual QA captures them.
    /// </summary>
    [ExecuteAlways]
    public sealed class WorldInstances : MonoBehaviour
    {
        public WorldInstanceSet set;
        [Tooltip("Multiplier on all switch/cull distances on top of QualitySettings.lodBias")]
        public float distanceScale = 1f;
        [Tooltip("Region LOD multiplier for trees and props (ADR 0282). Parked vehicles use their own range.")]
        public float lodRangeScale = 1f;
        [Tooltip("Camera types that receive instances")]
        public bool includeSceneViewCamera = true;

        const int BatchSize = 1023;

        // Per (prototype, lod) batch state.
        Matrix4x4[][] m_Batch;
        Vector4[][] m_WearBatch;
        int[] m_BatchCount;
        Bounds[] m_BatchBounds;
        int[] m_BatchOffset;    // prototype → first batch slot
        readonly Plane[] m_Planes = new Plane[6];
        Vector3 m_Origin = new Vector3(float.NaN, 0f, 0f);   // region root position the world copies were made for
        Matrix4x4[] m_World;    // instance matrices in Unity world space (asset stores region-root space)
        Vector4[] m_WorldWear;
        bool[] m_HasWear;
        MaterialPropertyBlock m_WearMpb;
        static readonly int k_KamionSignWear = Shader.PropertyToID("_KamionSignWear");
        Bounds[] m_CellBounds;  // cell bounds in world space
        Camera m_Camera;

        public struct Stats
        {
            public int Draws, Instances, Triangles, VisibleCells, HlodCells;
            // Submitted triangles, including both draws during a fade. Merged forest meshes are separate.
            public int HlodTriangles;
            public LodTriangles Trees, Props;
            /// <summary>ADR 0240: instanced submesh draws / triangles submitted as main-light shadow casters (before the
            /// shadow-distance culling of the pipeline; props cast from LOD0 only).</summary>
            public int ShadowDraws, ShadowTriangles;
        }
        public struct LodTriangles
        {
            public int Lod0, Lod1, Lod2Plus;
            public int Total => Lod0 + Lod1 + Lod2Plus;

            internal void Add(int lod, int triangles)
            {
                if (lod == 0) Lod0 += triangles;
                else if (lod == 1) Lod1 += triangles;
                else Lod2Plus += triangles;
            }
        }

        /// <summary>Counters of the last camera rendered (visual QA / diagnostics).</summary>
        public static Stats Last;

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            QualityProfileApplier.Applied += OnTierApplied;
            m_TierRead = false;
            m_TreeCull = -1f;
            SyncLampSet();
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            QualityProfileApplier.Applied -= OnTierApplied;
            StreetLamps.RemoveHeads(this);
            m_LampSet = null;
            ReleaseMaterials();
        }

        void Allocate()
        {
            if (set == null || set.prototypes == null) return;
            int slots = 0;
            m_BatchOffset = new int[set.prototypes.Length];
            for (int p = 0; p < set.prototypes.Length; p++) { m_BatchOffset[p] = slots; slots += set.prototypes[p].lods.Length; }
            m_Batch = new Matrix4x4[slots][];
            m_BatchCount = new int[slots];
            m_BatchBounds = new Bounds[slots];
            m_WearBatch = new Vector4[slots][];
            m_HasWear = new bool[set.prototypes.Length];
            m_WearMpb ??= new MaterialPropertyBlock();
            // The procedural renderer can reuse another tile's prototype library.
            // Count local runs once. Each instance enters a given LOD at most once per camera.
            var localCounts = new int[set.prototypes.Length];
            if (set.runs != null)
                foreach (var run in set.runs) localCounts[run.prototype] += run.count;
            m_Thin = new bool[set.prototypes.Length];
            m_ThinCaster = new bool[set.prototypes.Length];
            m_FixedCull = new bool[set.prototypes.Length];
            m_Ends = new float[set.prototypes.Length][];
            m_Lod0Min = new float[set.prototypes.Length];
            for (int p = 0; p < set.prototypes.Length; p++)
            {
                var pr = set.prototypes[p];
                // Keep the existing flush order. An ordinary sparse batch must not fill up
                // on the last Append, or it would draw before the final prototype/LOD loop.
                int capacity = pr.groundBaseDepth > 0f ? Mathf.Clamp(pr.count, 1, BatchSize)
                    : Mathf.Min(localCounts[p], BatchSize - 1) + 1;
                for (int l = 0; l < pr.lods.Length; l++) m_Batch[m_BatchOffset[p] + l] = new Matrix4x4[capacity];
                bool hw = set.HasWear && (pr.name == "sign_post" || pr.name.StartsWith("plate_", StringComparison.Ordinal) || pr.name.StartsWith("board_", StringComparison.Ordinal));
                m_HasWear[p] = hw;
                if (hw) for (int l = 0; l < pr.lods.Length; l++) m_WearBatch[m_BatchOffset[p] + l] = new Vector4[BatchSize];
                m_Thin[p] = pr.name.StartsWith("tree_");
                // ADR 0240: thin street furniture (category or bounding box) casts nothing on tiers with thinCasterShadowsOff.
                m_ThinCaster[p] = pr.lods.Length > 0 && pr.lods[0] != null && ThinShadowCasterPolicy.IsThin(pr.name, pr.lods[0].bounds.size);
                m_FixedCull[p] = IsVehicle(pr.name);
                m_Lod0Min[p] = m_FixedCull[p] && pr.lods.Length > 1 ? VehicleLod0MinM : 0f;
                m_Ends[p] = (float[])pr.lodEndM.Clone();
                // Impostor forests: cap the cull distance (device measurement: DK8 forest 10 FPS on the A16 Medium,
                // 14 FPS on the S24+ High before thinning and this cap).
                if (m_Thin[p] && m_Ends[p].Length > 0) m_Ends[p][m_Ends[p].Length - 1] = Mathf.Min(m_Ends[p][m_Ends[p].Length - 1], m_TreeCull);
            }
            CachePropRules();
            m_Origin = new Vector3(float.NaN, 0f, 0f);
            m_PoleCull = 0f;
            for (int p = 0; p < set.prototypes.Length; p++)
            {
                var pr = set.prototypes[p];
                if ((pr.name.StartsWith("power_pole") || pr.name.StartsWith("pylon")) && m_Ends[p].Length > 0)
                    m_PoleCull = Mathf.Max(m_PoleCull, m_Ends[p][m_Ends[p].Length - 1]);
            }
        }

        static readonly int k_WireFade = Shader.PropertyToID("_KamionWireFade");
        static readonly int k_ImpostorBlend = Shader.PropertyToID("_KamionImpostorBlend");
        // crown-lod-s24: LOD1 cards -> impostor cross-fade (Kamion/Vegetation VegCutoff). Global per camera: x = tree card LOD
        // scale, y = band (share of the LOD1 end), z = 1 on; per material _LodFadeEndM = LOD1 end at scale 1 (0 = no fade).
        static readonly int k_TreeFade = Shader.PropertyToID("_KamionTreeFade");
        static readonly int k_LodFadeEnd = Shader.PropertyToID("_LodFadeEndM");
        /// <summary>crown-lod-s24: cross-fade band = last 25 % of the LOD1 distance (WORKING_VALUE; High 67.5-90 m).</summary>
        public const float TreeFadeBand = 0.25f;
        /// <summary>crown-lod-s24: alpha cutoff reduction of minified leaf cards / impostors (Kamion/Vegetation VegCutoffFill;
        /// WORKING_VALUE from the knyszyn-w spawn view; rq_leaffill A/B).</summary>
        public const float LeafMipFill = 0.3f;
        /// <summary>impostor-rebake-s24 (critic day27 # 7, route-s0426 "spikes"): a square leaf card seen nearly edge-on maps
        /// its whole texture onto a sliver - a thin stretched streak out of the crown. Kamion/Vegetation VegCardEdge raises
        /// the card cutoff to above 1 where the screen-space UV anisotropy says the card is seen at cos < CardEdgeFade.x and
        /// keeps it where cos > .y (smooth between). Global _KamionCardEdge; WORKING_VALUE (rq_cardedge A/B, 0 = off).</summary>
        public static readonly Vector2 CardEdgeFade = new Vector2(0.12f, 0.3f);
        static readonly int k_CardEdge = Shader.PropertyToID("_KamionCardEdge");
        float m_PoleCull;

        // Vegetation settings of the active tier (QualityProfile, ADR 0012 / device runs); the serialized fields below are
        // the fallback when no tier was applied (edit-mode tools without an applier).
        float m_TreeCull, m_TreeCard, m_ThinStart, m_HlodSwitch, m_HlodCull;
        int m_TreeShadowMask;
        bool[] m_ThinCaster;      // ADR 0240: per prototype, ThinShadowCasterPolicy
        bool m_ThinCastersOff;    // active tier: QualityProfile.Tier.thinCasterShadowsOff
        bool m_Trees = true;
        bool m_HighOnly = true;
        bool m_LeafA2C = true;
        bool m_LodFade;
        float[] m_FadeEnd;
        bool m_TierRead;
        bool m_UsePropRules;
        PcTier m_PropTier;
        WorldPropTierPolicy.Rule[] m_PropRules;

        void CachePropRules()
        {
            if (!m_UsePropRules) { m_PropRules = null; return; }
            var protos = set.prototypes;
            if (m_PropRules == null || m_PropRules.Length != protos.Length)
                m_PropRules = new WorldPropTierPolicy.Rule[protos.Length];
            for (int p = 0; p < protos.Length; p++)
                m_PropRules[p] = WorldPropTierPolicy.For(m_PropTier, protos[p].name);
        }

        void ReadTier()
        {
            m_TierRead = true;
            var t = QualityProfileApplier.Current;
            bool ok = QualityProfileApplier.HasCurrent && t.treeCullM > 0f;
            float cull = ok ? t.treeCullM : treeCullM;
            m_TreeCard = ok ? t.treeCardLodScale : treeLodScaleMax;
            m_ThinStart = ok ? t.treeThinStartM : thinStartM;
            m_TreeShadowMask = ok ? t.treeShadowLodMask : (TierLodBias < 1f ? 1 : 3);
            // forestHlodM: > 0 switch distance, < 0 off (rq_hlod=0), 0 = not set (profile before ADR 0015) → fallback field.
            m_HlodSwitch = ok && t.forestHlodM != 0f ? Mathf.Max(t.forestHlodM, 0f) : forestHlodM;
            m_HlodCull = ok && t.forestHlodM != 0f ? t.forestHlodCullM : forestHlodCullM;
            m_ThinCastersOff = QualityProfileApplier.HasCurrent && t.thinCasterShadowsOff;
            m_Trees = !RenderOverrides.Trees.HasValue || RenderOverrides.Trees.Value;
            m_HighOnly = DrawsHighOnly(QualityProfileApplier.HasCurrent, t.name);
            // ADR 0136 r2: per-tier vehicle cull (Low 150 m); 0 / no tier = the common VehicleCullM.
            m_TierVehicleCullM = QualityProfileApplier.HasCurrent && t.vehicleCullM > 0f ? t.vehicleCullM : VehicleCullM;
            m_UsePropRules = WorldPropTierPolicy.TryGetTier(PcGraphicsTiers.Enabled && QualityProfileApplier.HasCurrent, t.name, out m_PropTier);
            // Impostor view cross-fade (Kamion/Vegetation _IMPOSTOR): 2 views on Medium and up, the nearest view on Low
            // (half the texture fetches; ADR 0023 cost table). Tier = LOD bias (Low 0.5).
            Shader.SetGlobalFloat(k_ImpostorBlend, TierLodBias >= 0.75f ? 1f : 0f);
            m_LodFade = ok && t.treeLodFade && !RenderOverrides.AbImpostorOff;
            bool a2c = !ok || t.leafAlphaToCoverage;
            bool simple = ok && t.simpleFoliage;
            // Hero LOD0 can also be selected close to the site on Low. Gate thin-leaf lighting by the actual
            // active quality profile, never by LOD distance (including temporary mirror/extra-view bias).
            bool heroLeafHigh = UseHeroLeaf();
            // crown-lod-s24: the tier's A2C before the runtime copies are built (they copy m_LeafA2C; rq_a2c 0 was ignored in
            // edit-mode visual QA, where SetLeafAlphaToCoverage leaves the assets alone).
            bool a2cChanged = a2c != m_LeafA2C;
            m_LeafA2C = a2c;
            if (m_Mats == null || simple != m_SimpleFoliage || heroLeafHigh != m_HeroLeafHigh) BuildMaterials(simple);
            if (a2cChanged || !Mathf.Approximately(cull, m_TreeCull)) SetLeafAlphaToCoverage(a2c);
            if (!Mathf.Approximately(cull, m_TreeCull)) { m_TreeCull = cull; m_Batch = null; }   // re-cap impostor distances
            if (m_Batch != null) CachePropRules();
        }

        /// <summary>Alpha-to-coverage on the alpha-clipped vegetation materials (URP Lit / Kamion/Vegetation _AlphaToMask render state).</summary>
        void SetLeafAlphaToCoverage(bool on)
        {
            if (set == null || set.materials == null) return;
            if (Application.isPlaying)   // never edit the assets in the editor (the runtime copies below are safe)
                foreach (var m in set.materials)
                    if (m != null && m.HasProperty("_AlphaToMask") && m.IsKeywordEnabled("_ALPHATEST_ON")) m.SetFloat("_AlphaToMask", on ? 1f : 0f);
            if (m_Mats != null && m_FoliageShader != null)
                foreach (var m in m_Mats)
                    if (m != null && m.shader == m_FoliageShader &&
                        (Application.isPlaying || (m_SimpleFoliage && m_FoliageShader.isSupported && m_OwnedMaterials.Contains(m))))
                        m.SetFloat("_AlphaToMask", on ? 1f : 0f);
        }

        // Materials actually submitted to the render pipeline. Edit-mode draws use transient copies.
        Material[] m_Mats;
        readonly HashSet<Material> m_OwnedMaterials = new HashSet<Material>();
        bool m_SimpleFoliage;
        bool m_HeroLeafHigh;
        Shader m_FoliageShader;

        /// <summary>A leaf card or impostor material: alpha-clipped and double sided (InstanceImporter.ProtoMaterial).</summary>
        static bool IsFoliage(Material m) =>
            m != null && m.IsKeywordEnabled("_ALPHATEST_ON") && m.HasProperty("_Cull") && m.GetFloat("_Cull") == 0f &&
            (m.name.StartsWith("M_leaves_") || m.name.StartsWith("M_impostor_") || m.name.StartsWith("M_forest_edge_") || m.name.StartsWith("M_fab_"));

        static bool UseHeroLeaf() => QualityProfileApplier.HasCurrent &&
            (QualityProfileApplier.Current.name == "High" || QualityProfileApplier.Current.name == "Ultra");

        void BuildMaterials(bool simple)
        {
            ReleaseMaterials();
            m_SimpleFoliage = simple;
            m_HeroLeafHigh = UseHeroLeaf();
            var src = set != null ? set.materials : null;
            if (src == null) { m_Mats = Array.Empty<Material>(); return; }
            m_Mats = (Material[])src.Clone();
            // Street lamp glass: per-instance-set copies that StreetLamps lights at dusk (review r4 L3, rendering-perf).
            var lampCopies = new Dictionary<Material, Material>();
            for (int i = 0; i < m_Mats.Length; i++)
            {
                var m = m_Mats[i];
                if (!StreetLamps.IsLampGlass(m)) continue;
                if (!lampCopies.TryGetValue(m, out var c))
                {
                    c = new Material(m) { name = m.name, hideFlags = HideFlags.DontSave };
                    m_OwnedMaterials.Add(c);
                    StreetLamps.RegisterGlass(c);
                    lampCopies[m] = c;
                }
                m_Mats[i] = c;
            }
            var qp = QualityProfile.Load();
            var template = qp != null ? qp.foliageMaterial : null;
            m_FoliageShader = template != null ? template.shader : null;
            if (simple && m_FoliageShader != null && m_FoliageShader.isSupported)
            {
                BuildFoliageMaterials(template);
                SetFadeEnds();
            }
            if (!Application.isPlaying) CopySharedEditorMaterials();
        }

        void CopySharedEditorMaterials()
        {
            // RenderMeshInstanced also runs in Edit Mode for QA. Keep imported prop materials (including
            // emissive traffic lenses and transparent car dirt) out of the editor render path.
            var copies = new Dictionary<Material, Material>();
            for (int i = 0; i < m_Mats.Length; i++)
            {
                var source = m_Mats[i];
                if (source == null || m_OwnedMaterials.Contains(source)) continue;
                if (!copies.TryGetValue(source, out var copy))
                {
                    copy = new Material(source)
                    {
                        name = source.name,
                        hideFlags = HideFlags.DontSave,
                        enableInstancing = source.enableInstancing
                    };
                    copies.Add(source, copy);
                    m_OwnedMaterials.Add(copy);
                }
                m_Mats[i] = copy;
            }
        }

        void BuildFoliageMaterials(Material template)
        {
            var copies = new Dictionary<Material, Material>();
            for (int i = 0; i < m_Mats.Length; i++)
            {
                var m = m_Mats[i];
                // ADR0070 r7: a runtime copy for this one hero shell only. Source assets remain URP Lit so Low
                // keeps its original shader/cost even when a near camera selects the shared LOD0 mesh.
                bool heroLeaf = m_HeroLeafHigh && m != null && m.name == "M_fire_station_thuja_shell";
                if (!IsFoliage(m) && !(m != null && m.shader == m_FoliageShader) && !heroLeaf) continue;
                if (!copies.TryGetValue(m, out var c) && m.shader == m_FoliageShader)
                {
                    // Generated on Kamion/Vegetation already (impostors, HLOD edge walls; ADR 0023): copy as is.
                    c = new Material(m) { name = m.name + " (simple)", hideFlags = HideFlags.DontSave, enableInstancing = true };
                    c.SetFloat("_AlphaToMask", m_LeafA2C ? 1f : 0f);
                    copies[m] = c;
                }
                else if (!copies.TryGetValue(m, out c))
                {
                    c = new Material(template) { name = m.name + " (simple)", hideFlags = HideFlags.DontSave, enableInstancing = true, renderQueue = m.renderQueue };
                    c.SetTexture("_BaseMap", m.GetTexture("_BaseMap"));
                    c.SetTextureScale("_BaseMap", m.GetTextureScale("_BaseMap"));
                    c.SetTextureOffset("_BaseMap", m.GetTextureOffset("_BaseMap"));
                    c.SetColor("_BaseColor", m.GetColor("_BaseColor"));
                    c.SetFloat("_Cutoff", m.GetFloat("_Cutoff"));
                    c.SetFloat("_Cull", 0f);
                    c.SetFloat("_AlphaToMask", m_LeafA2C ? 1f : 0f);
                    copies[m] = c;
                }
                VegetationCanopyPolicy.Apply(c);
                if (heroLeaf)
                {
                    c.SetFloat("_Transmission", 0.25f);
                    c.SetFloat("_CrownShade", 0f);
                }
                Game.Rendering.ForestFastPath.Register(c);   // ADR 0113: HLOD edge one-pass state, A/B
                m_OwnedMaterials.Add(c);
                m_Mats[i] = c;
            }
        }

        /// <summary>crown-lod-s24: LOD1 end (m at scale 1) of a tree prototype whose last LOD is an impostor, else 0.</summary>
        public static float FadeEndOf(string name, float[] lodEndM, int lodCount, string lastMaterialName)
        {
            if (name == null || !name.StartsWith("tree_") || lodCount < 3 || lodEndM == null || lodEndM.Length < lodCount) return 0f;
            return lastMaterialName != null && lastMaterialName.StartsWith("M_impostor_") ? lodEndM[lodCount - 2] : 0f;
        }

        void SetFadeEnds()
        {
            var protos = set.prototypes;
            m_FadeEnd = new float[protos.Length];
            for (int p = 0; p < protos.Length; p++)
            {
                var pr = protos[p];
                int n = pr.lods.Length;
                if (n < 3 || pr.lods[n - 1] == null || pr.lods[n - 2] == null) continue;
                var last = set.materials[pr.materialStart[n - 1]];
                float e = FadeEndOf(pr.name, pr.lodEndM, n, last != null ? last.name : null);
                if (e <= 0f) continue;
                bool ok = true;   // both LODs' foliage must be runtime Kamion/Vegetation copies (never edit the generated assets)
                for (int l = n - 2; l < n && ok; l++)
                    for (int sm = 0; sm < pr.lods[l].subMeshCount; sm++)
                    {
                        var m = m_Mats[pr.materialStart[l] + sm];
                        if (m != null && m.shader == m_FoliageShader && Array.IndexOf(set.materials, m) >= 0) ok = false;
                    }
                if (!ok) continue;
                for (int l = n - 2; l < n; l++)
                    for (int sm = 0; sm < pr.lods[l].subMeshCount; sm++)
                    {
                        var m = m_Mats[pr.materialStart[l] + sm];
                        if (m != null && m.shader == m_FoliageShader) m.SetFloat(k_LodFadeEnd, e);
                    }
                m_FadeEnd[p] = e;
            }
        }

        void ReleaseMaterials()
        {
            foreach (var m in m_OwnedMaterials)
            {
                if (m == null) continue;
                StreetLamps.UnregisterGlass(m);
                Game.Rendering.ForestFastPath.Unregister(m);
                if (Application.isPlaying) Destroy(m); else DestroyImmediate(m);
            }
            m_OwnedMaterials.Clear();
            m_Mats = null;
        }

        void OnTierApplied(QualityProfile.Tier t) => m_TierRead = false;

        int m_Decoded;
        WorldInstanceSet m_DecodedSet;

        /// <summary>Decode a slice before the streamed renderer is enabled. Translation follows the current origin in SyncOrigin.</summary>
        public bool PrepareMatrices(int budget)
        {
            if (set == null) return true;
            int n = set.Count;
            if (m_DecodedSet != set || m_World == null || m_World.Length != n)
            {
                m_DecodedSet = set;
                m_Decoded = 0;
                m_World = new Matrix4x4[n];
                m_WorldWear = null;
                m_Origin = new Vector3(float.NaN, 0f, 0f);
            }
            int end = m_Decoded + Mathf.Clamp(budget, 0, n - m_Decoded);
            for (; m_Decoded < end; m_Decoded++) m_World[m_Decoded] = set.LocalMatrix(m_Decoded);
            return m_Decoded == n;
        }

        /// <summary>World-space copies of matrices and cell bounds; redone only when the region root moves (floating origin).</summary>
        void SyncOrigin()
        {
            Vector3 o = transform.position;
            if (m_DecodedSet == set && m_World != null && m_World.Length == set.Count && o == m_Origin) return;
            int n = set.Count;
            // Non-streamed scenes and an early camera must also see complete transforms.
            PrepareMatrices(n);
            m_Origin = o;
            if (set.HasWear && (m_WorldWear == null || m_WorldWear.Length != n))
            {
                m_WorldWear = new Vector4[n];
                const float inv = 1f / 255f;
                var w = set.instanceWear;
                for (int i = 0; i < n; i++) { var c = w[i]; m_WorldWear[i] = new Vector4(c.r * inv, c.g * inv, c.b * inv, c.a * inv); }
            }
            for (int i = 0; i < n; i++)
            {
                var p = set.LocalPosition(i);
                m_World[i].m03 = p.x + o.x; m_World[i].m13 = p.y + o.y; m_World[i].m23 = p.z + o.z;
            }
            if (m_CellBounds == null || m_CellBounds.Length != set.cells.Length) m_CellBounds = new Bounds[set.cells.Length];
            for (int i = 0; i < set.cells.Length; i++) { var b = set.cells[i].bounds; b.center += o; m_CellBounds[i] = b; }
        }

        WorldInstanceSet m_LampSet;
        Vector3[] m_LampHeads;
        Vector4[] m_LampAxes;
        readonly Vector3[] m_LumPos = new Vector3[2];
        readonly Vector2[] m_LumArm = new Vector2[2];

        /// <summary>
        /// Luminaires of a lamp prototype in mesh space (ADR 0191): from the bounds of its lamp-glass submesh - one per arm,
        /// with the arm direction and sodium / LED; without a glass submesh the old head (top of the LOD0 bounds over
        /// its centre), symmetric LED. Returns the luminaire count (0-2); fills m_LumPos / m_LumArm.
        /// </summary>
        int PrototypeLuminaires(WorldInstanceSet.Prototype pr, out bool sodium)
        {
            sodium = false;
            var mesh = pr.lods[0];
            int m0 = pr.materialStart.Length > 0 ? pr.materialStart[0] : -1;
            for (int s = 0; m0 >= 0 && s < mesh.subMeshCount; s++)
            {
                int mi = m0 + s;
                if (mi >= set.materials.Length || !StreetLamps.IsLampGlass(set.materials[mi])) continue;
                var gb = mesh.GetSubMesh(s).bounds;
                if (gb.size.sqrMagnitude < 1e-6f) break;
                sodium = set.materials[mi].name.Contains("sodium");
                return StreetLampOptics.LuminairesFromGlass(gb, m_LumPos, m_LumArm);
            }
            var b = mesh.bounds;
            m_LumPos[0] = new Vector3(b.center.x, b.max.y - 0.25f, b.center.z);
            m_LumArm[0] = Vector2.zero;
            return 1;
        }

        /// <summary>Publish region-local luminaires when this tile becomes active or its asset changes.</summary>
        void SyncLampSet()
        {
            if (m_LampSet == set) return;
            m_LampSet = set;
            if (set == null)
            {
                StreetLamps.RemoveHeads(this);
                return;
            }
            int n = 0;
            foreach (var r in set.runs) if (r.prototype >= 0 && set.prototypes[r.prototype].name.StartsWith("lamp_")) n += 2 * r.count;
            if (m_LampHeads == null || m_LampHeads.Length != n) { m_LampHeads = new Vector3[n]; m_LampAxes = new Vector4[n]; }
            int k = 0;
            foreach (var r in set.runs)
            {
                if (r.prototype < 0) continue;
                var pr = set.prototypes[r.prototype];
                if (!pr.name.StartsWith("lamp_") || pr.lods.Length == 0 || pr.lods[0] == null) continue;
                int lum = PrototypeLuminaires(pr, out bool sodium);
                for (int i = 0; i < r.count; i++)
                {
                    var m = set.LocalMatrix(r.start + i);
                    for (int j = 0; j < lum && k < n; j++)
                    {
                        m_LampHeads[k] = m.MultiplyPoint3x4(m_LumPos[j]);
                        Vector3 a = m.MultiplyVector(new Vector3(m_LumArm[j].x, 0f, m_LumArm[j].y));
                        a.y = 0f;
                        bool road = a.sqrMagnitude > 1e-6f;
                        if (road) a.Normalize();
                        m_LampAxes[k++] = new Vector4(a.x, a.z, sodium ? 1f : 0f, road ? 1f : 0f);
                    }
                }
            }
            StreetLamps.SetHeads(this, m_LampHeads, m_LampAxes, k);
        }

        /// <summary>The tier LOD bias (not the temporary extra-view bias while a mirror renders; ADR 0068).</summary>
        static float TierLodBias => ExtraViewLod.Swapped ? ExtraViewLod.BaseLodBias : QualitySettings.lodBias;

        void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
        {
            SyncLampSet();
            if (set == null || set.cells == null || set.cells.Length == 0) return;
            if (cam.cameraType == CameraType.Preview || cam.cameraType == CameraType.Reflection) return;
            if (cam.cameraType == CameraType.SceneView && !includeSceneViewCamera) return;
            if (!m_TierRead) ReadTier();
            if (m_Batch == null || m_BatchOffset.Length != set.prototypes.Length) Allocate();
            Render(cam);
        }

        /// <summary>Culls and submits all instances for one camera.</summary>
        public void Render(Camera cam)
        {
            m_Camera = cam;
            SyncOrigin();
            // ADR 0106 GPU breakdown (rq_props, rq_ab trees|props): diagnostics only, shipping state = both on.
            bool trees = m_Trees && !RenderOverrides.AbTreesOff;
            bool props = RenderOverrides.Props != false && !RenderOverrides.AbPropsOff;
            SyncAbMasks();
            bool skipVehicles = RenderOverrides.AbVehicleNoExtraView && cam.TryGetComponent(out IExtraViewCamera _);   // ADR 0136 r2 A/B (diagnostics)
            bool overrideVehicleCull = RenderOverrides.VehicleCull.HasValue || RenderOverrides.AbVehicleCullM > 0f;
            GeometryUtility.CalculateFrustumPlanes(cam, m_Planes);
            Vector3 cp = cam.transform.position;
            // ADR 0068: extra views (mirrors) use their own LOD scale on the tier bias (Game.Core.ExtraViewLod), whatever
            // the order of the beginCameraRendering handlers.
            float scale = Mathf.Max(0.05f, ExtraViewLod.EffectiveLodBias(cam) * distanceScale * lodRangeScale);
            float far = cam.farClipPlane, far2 = far;   // far2: the chunk-merge loop runs before cells (same limit)
            // PC Low uses one card mesh through 40 m (60 m library LOD1 end). Mirrors retain their own LOD scale.
            bool nearCrowns = QualityProfileApplier.UseNearTreeCrowns && !cam.TryGetComponent(out IExtraViewCamera _);
            float treeLs = Mathf.Min(scale, m_TreeCard);
            if (nearCrowns) treeLs = Mathf.Max(treeLs, (40f / 60f) * distanceScale);
            treeLs *= RenderOverrides.AbTreeCardScale;
            bool fade = m_LodFade && m_FadeEnd != null && m_SimpleFoliage;
            Shader.SetGlobalVector(k_TreeFade, new Vector4(treeLs, TreeFadeBand, fade ? 1f : 0f, RenderOverrides.LeafFill ?? LeafMipFill));
            float ce1 = RenderOverrides.CardEdge ?? CardEdgeFade.y;
            Shader.SetGlobalVector(k_CardEdge, ce1 > 0f ? new Vector4(Mathf.Min(CardEdgeFade.x, ce1 * 0.5f), ce1, 1f, 0f) : Vector4.zero);
            // Power-line conductors (Kamion/World Wire) fade out with the cull distance of the poles that carry them
            // (REVIEW r4 W-H2: wires hung in the air over the DK8 forest on Low after the poles were culled).
            if (m_PoleCull > 0f)
            {
                float pc = Mathf.Min(m_PoleCull * scale, far);
                Shader.SetGlobalVector(k_WireFade, new Vector4(pc * 0.8f, pc, 0f, 0f));
            }
            var protos = set.prototypes;
            var cells = set.cells;
            var runs = set.runs;
            var mats = m_World;
            Last = default;

            // Forest HLOD per chunk (ADR 0015): a chunk whose nearest point is beyond the switch distance is drawn as one
            // merged mesh; its cells then skip their own HLOD draw (and their forest trees, as below).
            var groups = set.hlodGroups;
            int ng = groups != null ? groups.Length : 0;
            if (m_GroupFar == null || m_GroupFar.Length != ng) m_GroupFar = new bool[ng];
            Vector3 o = m_Origin;
            for (int g = 0; g < ng; g++)
            {
                var mesh = groups[g].mesh;
                bool gFar = false;
                if (mesh != null && trees && m_HlodSwitch > 0f)
                {
                    var gb = mesh.bounds; gb.center += o;
                    float d = Mathf.Sqrt(gb.SqrDistance(cp));
                    gFar = d > m_HlodSwitch;
                    if (gFar && (m_HlodCull <= 0f || d < m_HlodCull) && d < far2 && GeometryUtility.TestPlanesAABB(m_Planes, gb))
                        DrawMesh(mesh, groups[g].materialStart, gb);
                }
                m_GroupFar[g] = gFar;
            }

            for (int ci = 0; ci < cells.Length; ci++)
            {
                var cell = cells[ci];
                var b = m_CellBounds[ci];
                if (!GeometryUtility.TestPlanesAABB(m_Planes, b)) continue;
                float dNear = Mathf.Sqrt(b.SqrDistance(cp));
                if (dNear > far) continue;
                float dFar = FarDistance(b, cp);
                Last.VisibleCells++;
                // Forest HLOD (ADR 0015): beyond the tier's switch distance the cell mesh replaces its forest trees,
                // overlapping with a deterministic spatial thin-out across HlodFadeBandM instead of a hard 1-frame pop.
                bool hlod = false;
                int hlodForestStride = 1;
                if (cell.hlod > 0 && trees && m_HlodSwitch > 0f && set.hlods != null && cell.hlod <= set.hlods.Length)
                {
                    var h = set.hlods[cell.hlod - 1];
                    bool groupDrawn = h.group >= 0 && h.group < ng && m_GroupFar[h.group];
                    hlod = groupDrawn || dNear > m_HlodSwitch;
                    if (hlod)
                    {
                        Last.HlodCells++;
                        hlodForestStride = HlodOverlapStride(dNear, m_HlodSwitch, HlodFadeBandM);
                    }
                    if (hlod && !groupDrawn && (m_HlodCull <= 0f || dNear < m_HlodCull)) DrawMesh(h.mesh, h.materialStart, b);
                }
                for (int ri = cell.runStart; ri < cell.runStart + cell.runCount; ri++)
                {
                    var run = runs[ri];
                    if (hlod && run.forest && hlodForestStride == 0) continue;
                    if (run.highOnly && !m_HighOnly) continue;   // ADR 0132 p. 17: garden trees are not drawn on Low
                    var p = protos[run.prototype];
                    var ends = m_Ends[run.prototype];
                    if (!trees && m_Thin[run.prototype]) continue;
                    if (!props && !m_Thin[run.prototype]) continue;
                    if (m_AbHide != null && m_AbHide[run.prototype]) continue;   // ADR 0136 r2 A/B (diagnostics)
                    bool vehicle = m_FixedCull[run.prototype];
                    if (skipVehicles && vehicle) continue;
                    float ls = m_Thin[run.prototype] ? treeLs : scale;
                    float cs = vehicle ? distanceScale * VehicleCullFactor : scale;   // vehicle cull is independent of camera LOD bias
                    float l0 = m_Lod0Min[run.prototype] * distanceScale;   // vehicles: LOD0 floor on every tier
                    var rule = m_PropRules?[run.prototype] ?? default;
                    float cap = vehicle && overrideVehicleCull ? float.PositiveInfinity : rule.CullLimit(distanceScale);
                    ls *= rule.LodScale;
                    if (vehicle && RenderOverrides.AbVehicleLodScale != 1f) { ls *= RenderOverrides.AbVehicleLodScale; l0 *= RenderOverrides.AbVehicleLodScale; }
                    int ln = LodAt(ends, dNear, ls, cs, l0, cap), lf = LodAt(ends, dFar, ls, cs, l0, cap);
                    bool thinnable = m_Thin[run.prototype];
                    float cull = thinnable && ends.Length > 0 ? Mathf.Min(ends[ends.Length - 1] * cs, cap) : 0f;
                    int runHlodStride = hlod && run.forest ? hlodForestStride : 1;
                    int stride = thinnable ? Math.Max(ThinStride(dNear, scale, cull), runHlodStride) : runHlodStride;
                    int strideFar = thinnable ? Math.Max(ThinStride(dFar, scale, cull), runHlodStride) : runHlodStride;
                    // crown-lod-s24: inside the LOD1 -> impostor band both LODs are drawn (per instance).
                    float fe = fade && run.prototype < m_FadeEnd.Length ? m_FadeEnd[run.prototype] * ls : 0f, fs = fe * (1f - TreeFadeBand);
                    bool band = fe > 0f && dFar > fs && dNear < fe;
                    int lastLod = p.lods.Length - 1;
                    if (!band && ln == lf && (stride == strideFar || !thinnable))
                    {
                        if (ln < 0) continue;
                        if (stride == 1) Append(run.prototype, ln, mats, run.start, run.count, b);
                        else for (int i = run.start; i < run.start + run.count; i++) if ((i & (stride - 1)) == 0) Append(run.prototype, ln, mats, i, 1, b);
                        continue;
                    }
                    if (ln < 0) continue;   // nearest point already beyond the cull distance
                    for (int i = run.start; i < run.start + run.count; i++)
                    {
                        var m = mats[i];
                        float dx = m.m03 - cp.x, dy = m.m13 - cp.y, dz = m.m23 - cp.z;
                        float d = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
                        int instStride = thinnable ? Math.Max(ThinStride(d, scale, cull), runHlodStride) : runHlodStride;
                        if (instStride > 1 && (i & (instStride - 1)) != 0) continue;
                        int l = LodAt(ends, d, ls, cs, l0, cap);
                        if (l >= 0) Append(run.prototype, l, mats, i, 1, b);
                        if (band && l == lastLod - 1 && d > fs) Append(run.prototype, lastLod, mats, i, 1, b);
                    }
                }
            }
            for (int p = 0; p < protos.Length; p++)
                for (int l = 0; l < protos[p].lods.Length; l++)
                    Flush(p, l);
        }

        /// <summary>
        /// Distance thinning of trees (Mali-G57 measurement 2026-11-09: the DK8 forest ran at 10 FPS on Medium - alpha-tested
        /// impostor and card overdraw, ~9 000 instances in view). Beyond ThinStartM·lodBias every 2nd tree, beyond
        /// 2.5×, every 4th; the instance order inside a cell is the generator's (spatially mixed), so the thinning is
        /// uniform. Tiers with lodBias ≥ 1.5 (High) start much farther away.
        /// </summary>
        public float thinStartM = 90f;

        /// <summary>Smooth overlap band (m) past forestHlodM: interior forest trees thin out over the HLOD
        /// instead of disappearing in one frame. WORKING_VALUE.</summary>
        public const float HlodFadeBandM = 32f;

        /// <summary>Power-of-2 thinning stride for forest trees overlapping an active HLOD inside
        /// [switchM, switchM + bandM]; returns 0 past the band (HLOD drawn alone).</summary>
        public static int HlodOverlapStride(float dNear, float switchM, float bandM = HlodFadeBandM)
        {
            if (dNear <= switchM) return 1;
            if (bandM <= 0f || dNear >= switchM + bandM) return 0;
            float t = (dNear - switchM) / bandM;
            return t < 0.33f ? 2 : t < 0.66f ? 4 : 8;
        }

        /// <summary>Power-of-2 thinning stride for individual trees, with an outer tail fade over the last
        /// 25 % before <paramref name="cullM"/> so roadside/isolated trees have no hard circular cutoff.</summary>
        public static int TreeThinStride(float d, float thinStartM, float scale, float thinScale, float cullM)
        {
            float s = thinStartM * scale * thinScale;
            // v3.4 kept the strides: a later start (1.5x, +25 % instances in the DK8 view) did not fit the A16 Low budget
            // with certainty (editor timing noise > the gain; ADR 0023). The forest edge reads dense through the HLOD.
            int baseStride = d < s ? 1 : d < 2.5f * s ? 2 : 4;
            if (cullM <= 0f || float.IsInfinity(cullM)) return baseStride;
            float fadeStart = cullM * 0.75f;
            if (d <= fadeStart) return baseStride;
            float t = (d - fadeStart) / (cullM - fadeStart);
            int tail = t < 0.35f ? 8 : t < 0.70f ? 16 : 32;
            return tail > baseStride ? tail : baseStride;
        }

        int ThinStride(float d, float scale, float cull = 0f) =>
            TreeThinStride(d, m_ThinStart, scale, RenderOverrides.AbTreeThinScale, cull);

        [Tooltip("Upper limit of the LOD-bias factor for tree card LODs (LOD0/LOD1). Device measurement 2026-11-09, DK8 forest " +
                 "QA camera: A16 Low (bias 0.5) 30 FPS, Medium (0.8) 10-14 FPS, S24+ High (1.5) 14-15 FPS - overdraw of alpha-" +
                 "tested leaf cards. Cards beyond 10 m / 30 m become impostors on every tier.")]
        public float treeLodScaleMax = 0.5f;

        bool[] m_Thin;

        // ADR 0136 r2 diagnostics: per-prototype masks of the prefix A/B (RenderOverrides.AbPropsPrefix / AbPropShadowPrefix),
        // rebuilt only when the override array changes (A/B window switch), null in the shipping state.
        bool[] m_AbHide, m_AbNoShadow;
        string[] m_AbHideSrc, m_AbShadowSrc;
        float m_VehicleCullFactor = 1f;
        float m_TierVehicleCullM = VehicleCullM;
        float VehicleCullFactor => m_VehicleCullFactor;

        void SyncAbMasks()
        {
            if (!ReferenceEquals(m_AbHideSrc, RenderOverrides.AbPropsPrefix) || (m_AbHide != null && m_AbHide.Length != set.prototypes.Length))
            {
                m_AbHideSrc = RenderOverrides.AbPropsPrefix;
                m_AbHide = PrefixMask(m_AbHideSrc);
            }
            if (!ReferenceEquals(m_AbShadowSrc, RenderOverrides.AbPropShadowPrefix) || (m_AbNoShadow != null && m_AbNoShadow.Length != set.prototypes.Length))
            {
                m_AbShadowSrc = RenderOverrides.AbPropShadowPrefix;
                m_AbNoShadow = PrefixMask(m_AbShadowSrc);
            }
            m_VehicleCullFactor = (RenderOverrides.AbVehicleCullM > 0f ? RenderOverrides.AbVehicleCullM : m_TierVehicleCullM) / VehicleCullM;
        }

        bool[] PrefixMask(string[] prefixes)
        {
            if (prefixes == null || prefixes.Length == 0) return null;
            var m = new bool[set.prototypes.Length];
            for (int p = 0; p < m.Length; p++)
            {
                string n = set.prototypes[p].name;
                if (n.StartsWith("tree_")) continue;
                foreach (var x in prefixes)
                    if (x == "all" || (x.Length > 0 && n.StartsWith(x))) { m[p] = true; break; }
            }
            return m;
        }
        bool[] m_FixedCull;
        float[][] m_Ends;
        float[] m_Lod0Min;

        /// <summary>Cull distance (m) of parked vehicles on every tier (ADR 0041 v4, REVIEW r6 W-N6: Low culled the truck
        /// rigs at 60 m and the cars at 200 m, High at 180 / 600 m, so the same cab-dash frame showed different content).
        /// Only the LOD switches scale with lodBias. WORKING_VALUE; mirrored in build_world.py VEHICLE_CULL_M.</summary>
        public const float VehicleCullM = 300f;

        /// <summary>Floor (m) of the LOD0 distance of parked vehicles on every tier (ADR 0041 r8, REVIEW r7 N-14): LOD0 ends
        /// at max(policy x lodBias, this). Low (lodBias 0.5) switched cars to LOD1 at 12.5 m, so the cars next to the route
        /// (8-12 m from the cab) had disc wheels and no lamps while High showed rims and plates. With 16 m a car parked
        /// beside the lane is LOD0 on every tier. WORKING_VALUE; mirrored in build_world.py VEHICLE_LOD0_MIN_M.</summary>
        public const float VehicleLod0MinM = 16f;

        /// <summary>Runs flagged <see cref="WorldInstanceSet.Run.highOnly"/> (instance records with "tier": "high", ADR 0132
        /// p. 17) are skipped on the Low tier only; Medium and up, and tools without an applied tier, draw them.</summary>
        public static bool DrawsHighOnly(bool hasTier, string tierName) =>
            !hasTier || !string.Equals(tierName, "Low", System.StringComparison.OrdinalIgnoreCase);

        /// <summary>Vehicle prototypes and their contact-shadow patch prototypes ("contact_&lt;spec hash&gt;", ADR 0050): fixed cull.</summary>
        public static bool IsVehicle(string proto) =>
            proto.StartsWith("car_") || proto.StartsWith("van_") || proto.StartsWith("tractor_") || proto.StartsWith("trailer_") ||
            proto.StartsWith("contact_");

        [Tooltip("Cull distance of trees and shrubs (m at lodBias 1), caps the baked impostor distance")]
        public float treeCullM = 600f;

        static float FarDistance(Bounds b, Vector3 p)
        {
            Vector3 d = new Vector3(Mathf.Max(Mathf.Abs(p.x - b.min.x), Mathf.Abs(p.x - b.max.x)),
                Mathf.Max(Mathf.Abs(p.y - b.min.y), Mathf.Abs(p.y - b.max.y)),
                Mathf.Max(Mathf.Abs(p.z - b.min.z), Mathf.Abs(p.z - b.max.z)));
            return d.magnitude;
        }

        /// <summary>LOD index for distance d: switch distances × <paramref name="lodScale"/>, the cull distance (last end) × <paramref name="cullScale"/>;
        /// LOD0 (when it is not the only LOD) reaches at least <paramref name="lod0Min"/> metres.</summary>
        public static int LodAt(float[] ends, float d, float lodScale, float cullScale, float lod0Min = 0f,
            float cullCap = float.PositiveInfinity)
        {
            if (d >= cullCap) return -1;
            int last = ends.Length - 1;
            for (int l = 0; l < ends.Length; l++)
            {
                float e = ends[l] * (l == last ? cullScale : lodScale);
                if (l == 0 && l != last && e < lod0Min) e = lod0Min;
                if (d < e) return l;
            }
            return -1;
        }

        [Tooltip("Forest HLOD switch distance (m to the cell bounds) when no tier was applied; QualityProfile.forestHlodM per tier")]
        public float forestHlodM = 120f;
        [Tooltip("Forest HLOD cull distance (0 = none) when no tier was applied")]
        public float forestHlodCullM = 0f;

        bool[] m_GroupFar;


        /// <summary>A forest HLOD mesh (cell or chunk merge), region-root space, no shadows (beyond every tier's shadow distance).</summary>
        void DrawMesh(Mesh mesh, int materialStart, Bounds b)
        {
            if (mesh == null || RenderOverrides.AbHlodOff) return;   // ADR 0106 A/B (diagnostics)
            var mats = m_Mats ?? set.materials;
            var trs = Matrix4x4.Translate(m_Origin);
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = Game.Rendering.ForestFastPath.Canopy(mats[materialStart + s]);   // ADR 0113: Kamion/Forest Canopy on forestFast tiers
                if (mat == null) continue;
                // ADR 0106 A/B (diagnostics): 1 = no canopy (opaque) submeshes, 2 = no edge-wall (Kamion/Vegetation) submeshes.
                if (RenderOverrides.AbHlodPart != 0 && (RenderOverrides.AbHlodPart == 2) == (mat.shader == m_FoliageShader)) continue;

                var rp = new RenderParams(mat)
                {
                    camera = m_Camera,
                    worldBounds = b,
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = true,
                    layer = gameObject.layer,
                    lightProbeUsage = LightProbeUsage.Off,
                    reflectionProbeUsage = ReflectionProbeUsage.Off,
                };
                Graphics.RenderMesh(rp, mesh, s, trs);
                Last.Draws++;
                int triangles = (int)(mesh.GetIndexCount(s) / 3);
                Last.Triangles += triangles;
                Last.HlodTriangles += triangles;
            }
        }

        void Append(int proto, int lod, Matrix4x4[] src, int start, int count, Bounds cellBounds)
        {
            if (RenderOverrides.AbImpostorOff && m_Thin[proto] && lod > 0 && lod == set.prototypes[proto].lods.Length - 1) return;   // ADR 0106 A/B
            int slot = m_BatchOffset[proto] + lod;
            int capacity = m_Batch[slot].Length;
            bool hw = m_HasWear != null && m_HasWear[proto] && m_WorldWear != null && m_WearBatch[slot] != null;
            while (count > 0)
            {
                int n = Mathf.Min(count, capacity - m_BatchCount[slot]);
                Array.Copy(src, start, m_Batch[slot], m_BatchCount[slot], n);
                if (hw) Array.Copy(m_WorldWear, start, m_WearBatch[slot], m_BatchCount[slot], n);
                if (m_BatchCount[slot] == 0) m_BatchBounds[slot] = cellBounds;
                else m_BatchBounds[slot].Encapsulate(cellBounds);
                m_BatchCount[slot] += n;
                start += n; count -= n;
                if (m_BatchCount[slot] == capacity) Flush(proto, lod);
            }
        }

        void Flush(int proto, int lod)
        {
            int slot = m_BatchOffset[proto] + lod;
            int n = m_BatchCount[slot];
            if (n == 0) return;
            var p = set.prototypes[proto];
            var mesh = p.lods[lod];
            var b = m_BatchBounds[slot];
            // Tree casters per tier (QualityProfile.treeShadowLodMask): LOD1 tree cards in the shadow pass doubled the
            // forest cost on the A16 (Low/Medium cast from LOD0 only).
            int mask = m_Thin[proto] ? (RenderOverrides.AbTreeShadowOff ? 0 : p.shadowLodMask & m_TreeShadowMask) : p.shadowLodMask;
            if (m_PropRules?[proto].SuppressShadows == true) mask = 0;
            if (m_AbNoShadow != null && m_AbNoShadow[proto]) mask = 0;   // ADR 0136 r2 A/B (diagnostics)
            if (m_ThinCastersOff && m_ThinCaster[proto]) mask = 0;       // ADR 0240: Low cannot resolve thin casters
            var shadows = (mask & (1 << lod)) != 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            int m0 = p.materialStart[lod];
            bool archedLamp = p.name.StartsWith("lamp_arc_", StringComparison.Ordinal);
            bool useWear = m_HasWear != null && m_HasWear[proto] && m_WearBatch[slot] != null;
            if (useWear)
            {
                m_WearMpb.Clear();
                m_WearMpb.SetVectorArray(k_KamionSignWear, m_WearBatch[slot]);
            }
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = (m_Mats ?? set.materials)[m0 + s];
                if (mat == null) continue;
                var rp = new RenderParams(mat)
                {
                    camera = m_Camera,
                    worldBounds = b,
                    shadowCastingMode = set.noShadowMaterials.Length > 0 && Array.IndexOf(set.noShadowMaterials, m0 + s) >= 0 ? ShadowCastingMode.Off : shadows,
                    receiveShadows = true,
                    layer = gameObject.layer,
                    lightProbeUsage = LightProbeUsage.Off,
                    reflectionProbeUsage = ReflectionProbeUsage.Off,
                    motionVectorMode = MotionVectorGenerationMode.Camera,
                    matProps = useWear ? m_WearMpb : null,
                };
                if (archedLamp && mat.name == "M_steel_galv")
                    rp.renderingLayerMask = StreetLamps.ArchedLampSteelRenderingLayer;
                Graphics.RenderMeshInstanced(rp, mesh, s, m_Batch[slot], n);
                Last.Draws++;
                int triangles = (int)(mesh.GetIndexCount(s) / 3) * n;
                Last.Triangles += triangles;
                if (m_Thin[proto]) Last.Trees.Add(lod, triangles);
                else Last.Props.Add(lod, triangles);
                if (rp.shadowCastingMode != ShadowCastingMode.Off) { Last.ShadowDraws++; Last.ShadowTriangles += triangles; }
            }
            Last.Instances += n;
            m_BatchCount[slot] = 0;
        }

    }
}
