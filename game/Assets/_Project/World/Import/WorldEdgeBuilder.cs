using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.Build;
using Game.Vehicle.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static Game.World.Import.MiniJson;

namespace Game.World.Import
{
    /// <summary>
    /// Edge of the imported region (ADR 0082, ADR 0085). The generated data stop at the region bbox; before this builder
    /// the roads ran into a white void there and the vehicle fell out of the world (owner recording 2026-11-10, 116 s).
    /// Built at import, in region-root space:
    /// - <see cref="WorldBoundary"/> on the region root (drivable rectangle + closures) for the runtime safety net,
    /// - an apron: the terrain border extruded outwards to beyond the far clip plane (no collision; the safety net
    ///   recovers a vehicle that gets there), with ground-mask vertex colours (forest floor, unmown meadow, soil),
    /// - a straight road stub graded onto the apron behind every main road that leaves the region,
    /// - a road closure <see cref="ClosureSetbackM"/> inside the edge on each of those roads: a row of concrete
    ///   barriers with a red/white U-20 board on posts, and a box collider (the physical end of the road),
    /// - a 4-sector far-field backdrop (<c>FarField_far_north</c>, <c>FarField_far_east</c>, <c>FarField_far_south</c>,
    ///   <c>FarField_far_west</c>) built from real GUGiK BDOT10k + LoD1 + OSM ring data (ADR 0085), shadow-free and
    ///   collider-free.
    /// </summary>
    public static class WorldEdgeBuilder
    {
        /// <summary>Closures stand this far inside the region edge, measured along the road [m].</summary>
        public const float ClosureSetbackM = 60f;
        public const float ApronReachM = 2600f;
        public const float ApronEaseM = 600f;
        public const float StubLengthM = 420f;
        const float SampleStepM = 16f;
        static readonly float[] k_RingDist = { -1f, 0f, 30f, 80f, 160f, 280f, 440f, 600f, ApronReachM };
        // ADR 0298 (knyszyn-p2-s24, review 2026-11-18 N1: seam 15-22 sRGB levels between the tile and the apron). The apron
        // ring at the edge takes the terrain's own ground masks (COLOR_0 of the terrain band along the border) and blends to
        // the apron mask by the 30 m ring; rural tiles (every region but C) flag the apron as arable farmland so the
        // per-pixel field mosaic (KamionFieldMosaic.hlsl) runs on unbroken across the edge. Context of one Build call.
        const float BorderBlendM = 30f;
        static Func<Vector2, Color32?> s_BorderMask;
        static bool s_FarmApron;
        static readonly string[] k_FarSectors = { "far_north", "far_east", "far_south", "far_west" };

        /// <summary>Batch entry point to rebuild WorldEdge (apron + closures + far-field) in WorldC and WorldC_High in place.</summary>
        public static void RebuildEdgeBatch()
        {
            int exit = 1;
            try
            {
                string region = EditorTools.Arg("-region", "bialystok-industrial-c");
                var r = RegionImporter.LoadForEdge(region);
                foreach (var tier in RegionImporter.Tiers)
                {
                    string scenePath = r.ScenePath(tier);
                    if (!File.Exists(Path.Combine(EditorTools.ProjectRoot, scenePath))) continue;
                    var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    var rootGo = GameObject.Find("Region_" + region);
                    if (rootGo == null) throw new InvalidOperationException($"Region_{region} not found in {scenePath}");
                    foreach (var wb in rootGo.GetComponents<WorldBoundary>()) UnityEngine.Object.DestroyImmediate(wb);
                    var oldEdge = rootGo.transform.Find("WorldEdge");
                    if (oldEdge != null) UnityEngine.Object.DestroyImmediate(oldEdge.gameObject);
                    var mcs = rootGo.GetComponentsInChildren<MeshCollider>(true);
                    foreach (var mc in mcs) mc.enabled = true;
                    Physics.SyncTransforms();
                    Build(r, rootGo.transform, tier);
                    foreach (var mc in mcs) mc.enabled = false;
                    EditorSceneManager.SaveScene(scene);
                }
                AssetDatabase.SaveAssets();
                exit = 0;
                Debug.Log($"REBUILD_EDGE_RESULT: OK region={region}");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Debug.Log("REBUILD_EDGE_RESULT: FAILED");
            }
            if (Application.isBatchMode) EditorApplication.Exit(exit);
        }

        public static void Build(RegionImporter.Result r, Transform root, string tier)
        {
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (var ch in r.Chunks) { min = Vector2.Min(min, ch.Min); max = Vector2.Max(max, ch.Max); }
            var boundary = root.gameObject.AddComponent<WorldBoundary>();
            boundary.minEN = min; boundary.maxEN = max;

            var edge = new GameObject("WorldEdge").transform;
            edge.SetParent(root, false);
            Physics.SyncTransforms();

            var exits = ReadBoundaryEnds(GraphPath(r.Region), r.AnchorX, r.AnchorY, min, max);
            boundary.graphCuts = PlanClosures(exits).ToArray();
            exits.RemoveAll(e => e.graphOnly);
            var planned = PlanClosures(exits);
            var raw = new List<WorldBoundary.Closure>();
            var stubs = new List<(Vector3 start, Vector2 dir, float width)>();
            for (int k = 0; k < exits.Count; k++)
            {
                var ex = exits[k];
                if (!RoadY(root, ex.closureEN, out float cy)) continue;
                var pc = planned[k];
                pc.localPos.y = cy;
                raw.Add(pc);
                Vector2 inside = ex.edgeEN - ex.edgeDir * 1.5f;
                if (RoadY(root, inside, out float ey))
                {
                    var cand = new Vector3(ex.edgeEN.x, ey, ex.edgeEN.y);
                    int nearIdx = stubs.FindIndex(s => SameRoadContinuation(s.start, s.dir, ex.edgeEN, ex.edgeDir));
                    if (nearIdx >= 0)
                    {
                        if (ex.width > stubs[nearIdx].width) stubs[nearIdx] = (cand, ex.edgeDir, ex.width);
                    }
                    else stubs.Add((cand, ex.edgeDir, ex.width));
                }
            }
            // ADR 0169: ONE list of closures for the runtime data, the colliders and the visible meshes. A carriageway
            // and its slip lane, crossing roads at a junction next to the edge and neighbouring carriageways are
            // resolved here, once, so nothing is built twice at the same place.
            var closures = ResolveClosures(raw);
            var conflicts = FindClosureConflicts(closures);
            if (conflicts.Count > 0)
                throw new InvalidDataException($"world edge: {conflicts.Count} closure rows overlap after ResolveClosures (first: {closures[conflicts[0].a].road} x {closures[conflicts[0].b].road}, {conflicts[0].gapM:F2} m)");
            for (int i = 0; i < closures.Count; i++)
            {
                var c = closures[i];
                if (!RoadY(root, new Vector2(c.localPos.x, c.localPos.z), out float y))
                    throw new InvalidDataException($"world edge: no road/terrain under resolved closure {c.road}");
                c.localPos.y = y;
                closures[i] = c;
            }
            boundary.closures = closures.ToArray();

            // ---- apron + road stubs (one mesh asset per region, updated in place so both tier scenes keep the reference) ----
            string meshPath = $"{r.Dir}/Meshes/world_edge.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            bool created = mesh == null;
            if (created) mesh = new Mesh { name = "world_edge" };
            s_FarmApron = r.Region != RegionScenes.RegionC;
            s_BorderMask = BorderMaskSampler(r, tier, min, max);
            try { BuildApron(mesh, root, min, max, stubs); }
            finally { s_BorderMask = null; s_FarmApron = false; }
            if (created) AssetDatabase.CreateAsset(mesh, meshPath); else EditorUtility.SetDirty(mesh);
            var apron = new GameObject("Apron");
            apron.transform.SetParent(edge, false);
            apron.AddComponent<MeshFilter>().sharedMesh = mesh;
            var amr = apron.AddComponent<MeshRenderer>();
            amr.sharedMaterials = new[] { Mat(r, "terrain_grass"), Mat(r, "road_asphalt", "road_asphalt_new", "terrain_grass") };
            amr.shadowCastingMode = ShadowCastingMode.Off;
            amr.lightProbeUsage = LightProbeUsage.Off;
            amr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            // ADR 0235: the same apron cut into four sides (Apron_N/E/S/W, saved inactive) so the streamer can hide
            // only the side where a neighbouring tile is loaded. "Apron" itself stays the default (contract ADR 0085).
            BuildApronPieces(mesh, edge, amr.sharedMaterials, min, max, r.Dir);

            // ---- far-field backdrop sectors (ADR 0085) ----
            int farTris = BuildFarField(r, edge, tier, min, max);

            // One independently switchable renderer per closure. A proximity cluster could span two tile sides:
            // its collider opened with one neighbour, but its boards stayed visible until BOTH sides opened.
            string closurePath = $"{r.Dir}/Meshes/world_edge_closures.asset";
            var host = AssetDatabase.LoadAssetAtPath<Mesh>(closurePath);
            if (host == null) { host = new Mesh { name = "world_edge_closures" }; AssetDatabase.CreateAsset(host, closurePath); }
            var existing = AssetDatabase.LoadAllAssetsAtPath(closurePath).OfType<Mesh>().Where(m => m != host).ToDictionary(m => m.name, m => m);
            var mats = new[]
            {
                Mat(r, "concrete_wall", "concrete_plinth", "road_concrete", "bridge_concrete"),
                Mat(r, "far_field_buildings"),
            };
            var keep = new HashSet<string>();
            int closureTris = 0;
            for (int i = 0; i < closures.Count; i++)
            {
                var c = closures[i];
                string name = $"closure_single_{i:00}";
                keep.Add(name);
                if (!existing.TryGetValue(name, out var cm))
                {
                    cm = new Mesh { name = name };
                    AssetDatabase.AddObjectToAsset(cm, host);
                }
                // Geometry in the collider's frame: elevation/heading applied exactly once by its Transform.
                BuildClosureMesh(cm, c);
                EditorUtility.SetDirty(cm);
                closureTris += (int)((cm.GetIndexCount(0) + cm.GetIndexCount(1)) / 3);
                BuildClosureObject(edge, i, c, cm, mats);
            }
            foreach (var kv in existing)
                if (!keep.Contains(kv.Key)) UnityEngine.Object.DestroyImmediate(kv.Value, true);
            EditorUtility.SetDirty(host);
            Debug.Log($"[IMPORT] world edge (tier {tier}): bounds E {min.x:F0}..{max.x:F0} N {min.y:F0}..{max.y:F0}, {exits.Count} roads leave the region, " +
                      $"{raw.Count} graph closures {ClosureSetbackM:F0} m inside resolved to {closures.Count} (one list: colliders = boards), in {closures.Count} independent renderers ({closureTris} tris), {stubs.Count} road stubs, apron {mesh.vertexCount} verts to {ApronReachM:F0} m, far-field {farTris} tris");
        }

        // ADR 0308: + the four corner quadrants as their own pieces. They are the only apron ground over a DIAGONAL
        // neighbour tile, which never opens a seam with this tile (the streamer hides them when that tile is ready).
        static readonly Streaming.TileSide[] k_ApronSides = { Streaming.TileSide.N, Streaming.TileSide.E, Streaming.TileSide.S, Streaming.TileSide.W,
                                                              Streaming.TileSide.NE, Streaming.TileSide.SE, Streaming.TileSide.SW, Streaming.TileSide.NW };

        /// <summary>
        /// Splits the apron mesh by side (ADR 0235): each triangle goes to the side its centroid lies beyond
        /// (<see cref="Streaming.EdgeSides.ApronSide"/>, corners split diagonally; the ring just inside the edge goes to the
        /// nearest side). One sub-asset mesh per side in Meshes/world_edge_sides.asset, updated in place; objects inactive.
        /// </summary>
        static void BuildApronPieces(Mesh src, Transform edge, Material[] mats, Vector2 min, Vector2 max, string dir)
        {
            string path = $"{dir}/Meshes/world_edge_sides.asset";
            var host = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (host == null) { host = new Mesh { name = "world_edge_sides" }; AssetDatabase.CreateAsset(host, path); }
            var existing = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().Where(m => m != host).ToDictionary(m => m.name, m => m);
            var v = src.vertices;
            var nrm = src.normals;
            var col = src.colors32;
            var uv0 = new List<Vector2>(); src.GetUVs(0, uv0);
            var uv1 = new List<Vector2>(); src.GetUVs(1, uv1);
            int subs = src.subMeshCount;
            var tris = new int[subs][];
            for (int k = 0; k < subs; k++) tris[k] = src.GetTriangles(k);
            foreach (var side in k_ApronSides)
            {
                var remap = new Dictionary<int, int>();
                var outTris = new List<int>[subs];
                for (int k = 0; k < subs; k++)
                {
                    outTris[k] = new List<int>();
                    var t = tris[k];
                    for (int i = 0; i + 2 < t.Length; i += 3)
                    {
                        Vector3 c = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
                        var ts = Streaming.EdgeSides.ApronCorner(c.x, c.z, min.x, min.y, max.x, max.y);
                        if (ts == Streaming.TileSide.None) ts = Streaming.EdgeSides.ApronSide(c.x, c.z, min.x, min.y, max.x, max.y);
                        if (ts == Streaming.TileSide.None) ts = Streaming.EdgeSides.NearestSide(c.x, c.z, min.x, min.y, max.x, max.y);
                        if (ts != side) continue;
                        for (int j = 0; j < 3; j++)
                        {
                            if (!remap.TryGetValue(t[i + j], out int ni)) { ni = remap.Count; remap.Add(t[i + j], ni); }
                            outTris[k].Add(ni);
                        }
                    }
                }
                string name = "apron_" + side;
                if (!existing.TryGetValue(name, out var m)) { m = new Mesh { name = name }; AssetDatabase.AddObjectToAsset(m, host); }
                m.Clear();
                m.indexFormat = src.indexFormat;
                var order = new int[remap.Count];
                foreach (var kv in remap) order[kv.Value] = kv.Key;
                m.SetVertices(order.Select(i => v[i]).ToArray());
                if (nrm.Length == v.Length) m.SetNormals(order.Select(i => nrm[i]).ToArray());
                if (col.Length == v.Length) m.SetColors(order.Select(i => col[i]).ToArray());
                if (uv0.Count == v.Length) m.SetUVs(0, order.Select(i => uv0[i]).ToArray());
                if (uv1.Count == v.Length) m.SetUVs(1, order.Select(i => uv1[i]).ToArray());
                m.subMeshCount = subs;
                for (int k = 0; k < subs; k++) m.SetTriangles(outTris[k], k, false);
                m.RecalculateBounds();
                EditorUtility.SetDirty(m);
                var go = new GameObject("Apron_" + side);
                go.transform.SetParent(edge, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                go.SetActive(false);
            }
            EditorUtility.SetDirty(host);
        }

        /// <summary>Node of the far-field GLB with the tall ring objects kept visible beyond the far plane (ADR 0141).</summary>
        public const string FarSkylineNode = "far_skyline";

        static int BuildFarField(RegionImporter.Result r, Transform edge, string tier, Vector2 min, Vector2 max)
        {
            string glbName = tier == "High" ? "far_field.glb" : "far_field.low.glb";
            string glbPath = Path.Combine(EditorTools.RepoRoot, "Data", "raw", "derived", r.Region, "world", glbName);
            if (!File.Exists(glbPath))
            {
                Debug.LogWarning($"[IMPORT] world edge: {glbPath} missing - skipping far-field backdrop");
                return 0;
            }
            var g = GlbReader.Load(glbPath);
            string assetPath = $"{r.Dir}/Meshes/{tier}/world_edge_far.asset";
            AssetDatabase.DeleteAsset(assetPath);
            var farHost = new Mesh { name = $"world_edge_far_{tier}" };
            AssetDatabase.CreateAsset(farHost, assetPath);

            int totalTris = 0;
            long totalBytes = 0;
            // Stable hierarchy contract used by recovery/integration checks (ADR 0085).
            // Identity parent: no renderer, collider, material or world-space geometry change.
            var farRoot = new GameObject("WorldFarField").transform;
            farRoot.SetParent(edge, false);
            foreach (var secName in k_FarSectors)
            {
                var nd = g.Find(secName);
                if (nd == null || nd.Primitives.Count == 0) continue;
                var secMats = new Material[nd.Primitives.Count];
                for (int i = 0; i < secMats.Length; i++)
                {
                    string mid = nd.Primitives[i].Material;
                    secMats[i] = Mat(r, mid, "far_field_buildings", "plaster_light");
                }
                var sm = WorldMeshBake.Compact($"{secName}_{tier}", nd.Primitives,
                    new WorldMeshBake.Options { Uv0 = true, Uv1 = true, Colors = true });
                AssetDatabase.AddObjectToAsset(sm, farHost);
                totalTris += (int)(sm.GetIndexCount(0) / 3) + (sm.subMeshCount > 1 ? (int)(sm.GetIndexCount(1) / 3) : 0);
                totalBytes += WorldMeshBake.GpuBytes(sm);

                var sgo = new GameObject($"FarField_{secName}");
                sgo.transform.SetParent(farRoot, false);
                sgo.AddComponent<MeshFilter>().sharedMesh = sm;
                var smr = sgo.AddComponent<MeshRenderer>();
                smr.sharedMaterials = secMats;
                smr.shadowCastingMode = ShadowCastingMode.Off;
                smr.receiveShadows = false;
                smr.lightProbeUsage = LightProbeUsage.Off;
                smr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            // ADR 0141: skyline (tall ring objects + far stand-ins of the region's landmark stacks). One renderer, the
            // sectors' material. Kamion/World Surface holds its flagged vertices in front of the far plane, so the
            // renderer must never be frustum-culled by distance: its bounds are grown over the whole tile (the camera
            // is always inside them). Sibling of WorldFarField, whose 4-sector contract (ADR 0085) stays as it is.
            var sky = g.Find(FarSkylineNode);
            if (sky != null && sky.Primitives.Count > 0)
            {
                var skyMats = new Material[sky.Primitives.Count];
                for (int i = 0; i < skyMats.Length; i++)
                    skyMats[i] = Mat(r, sky.Primitives[i].Material, "far_field_buildings", "plaster_light");
                var sm = WorldMeshBake.Compact($"{FarSkylineNode}_{tier}", sky.Primitives,
                    new WorldMeshBake.Options { Uv0 = true, Uv1 = true, Colors = true });
                sm.bounds = SkylineBounds(sm.bounds, min, max);
                AssetDatabase.AddObjectToAsset(sm, farHost);
                for (int i = 0; i < sm.subMeshCount; i++) totalTris += (int)(sm.GetIndexCount(i) / 3);
                totalBytes += WorldMeshBake.GpuBytes(sm);

                var sgo = new GameObject("FarSkyline");
                sgo.transform.SetParent(edge, false);
                sgo.AddComponent<MeshFilter>().sharedMesh = sm;
                var smr = sgo.AddComponent<MeshRenderer>();
                smr.sharedMaterials = skyMats;
                smr.shadowCastingMode = ShadowCastingMode.Off;
                smr.receiveShadows = false;
                smr.lightProbeUsage = LightProbeUsage.Off;
                smr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            r.MemoryBytes[$"{tier}/far_field"] = totalBytes;
            EditorUtility.SetDirty(farHost);
            return totalTris;
        }

        /// <summary>Skyline mesh bounds grown to contain the whole region tile (public for the EditMode test).</summary>
        public static Bounds SkylineBounds(Bounds mesh, Vector2 min, Vector2 max)
        {
            mesh.Encapsulate(new Vector3(min.x, mesh.min.y, min.y));
            mesh.Encapsulate(new Vector3(max.x, mesh.max.y, max.y));
            return mesh;
        }

        // ADR 0121: the old 30 m radius erased one carriageway at the Andersa and Tysiąclecia exits
        // (measured centreline gaps 12–15 m). Merge only near-coincident source ends with matching headings.
        static bool SameRoadContinuation(Vector3 start, Vector2 direction, Vector2 next, Vector2 nextDirection) =>
            Vector2.Distance(new Vector2(start.x, start.z), next) < 3f &&
            Vector2.Dot(direction.normalized, nextDirection.normalized) > 0.95f; // WORKING_VALUE source-end tolerance

        static float ClosureSpan(float roadWidth) => roadWidth + 5f;   // carriageway + shoulders / kerbs on both sides

        /// <summary>Length of the barrier row of a closure [m]: the resolved span when set (ADR 0169), else road width + 5 m.</summary>
        public static float ClosureSpan(WorldBoundary.Closure c) => c.spanM > 0f ? c.spanM : ClosureSpan(c.widthM);

        public static string GraphPath(string region) =>
            Path.Combine(Game.Editor.Build.EditorTools.RepoRoot, "Data", "Regions", region, "roads.graph.json");

        static Material Mat(RegionImporter.Result r, params string[] ids)
        {
            foreach (var id in ids) if (r.Materials.TryGetValue(id, out var m) && m != null) return m;
            throw new InvalidDataException("world edge: none of the materials exists: " + string.Join(", ", ids));
        }

        // ------------------------------------------------------------------------------------------------ road exits
        public struct RoadExit
        {
            public Vector2 edgeEN, edgeDir;        // point on the region edge, unit direction of the road leaving the region
            public Vector2 closureEN, closureDir;  // closure centre and the road direction there (towards the edge)
            public Streaming.TileSide exitSide;   // actual graph cut, independent of the tangent at the setback
            public string seamKey;
            internal bool graphOnly;
            public float width;
            public string road;
        }

        /// <summary>Roads cut by the region bbox: edges of roads.graph.json with a boundary node (build_region clips them there).
        /// The ONLY place that derives closures from the graph (ADR 0169; the Python copy in roads.barrier_audit is gone).
        /// Pure: no scene, no assets - public for the EditMode test on the committed graph.</summary>
        public static List<RoadExit> ReadExits(string path, double anchorX, double anchorY, Vector2 min, Vector2 max)
        {
            var exits = ReadBoundaryEnds(path, anchorX, anchorY, min, max);
            exits.RemoveAll(e => e.graphOnly);
            return exits;
        }

        static List<RoadExit> ReadBoundaryEnds(string path, double anchorX, double anchorY, Vector2 min, Vector2 max)
        {
            var exits = new List<RoadExit>();
            if (!File.Exists(path)) { Debug.LogWarning("[IMPORT] world edge: roads.graph.json missing - no closures"); return exits; }
            var setbacks = ReadSetbackOverrides(Path.Combine(Path.GetDirectoryName(path), SetbackOverridesFile));
            var g = Obj(Parse(File.ReadAllText(path)));
            var boundaryNodes = new HashSet<string>();
            foreach (var no in Arr(g.Get("nodes")))
            {
                var n = Obj(no);
                if (n.Get("boundary") is bool b && b) boundaryNodes.Add(Str(n.Get("id")));
            }
            // Edges per node: a boundary edge is often a short piece (the graph splits a road where an attribute
            // changes), so the setback walks on through nodes where the road simply continues (degree 2).
            var edgeList = Arr(g.Get("edges")).Select(Obj).ToList();
            var atNode = new Dictionary<string, List<Dictionary<string, object>>>();
            foreach (var e in edgeList)
                foreach (string key in new[] { Str(e.Get("from")), Str(e.Get("to")) })
                {
                    if (!atNode.TryGetValue(key, out var l)) atNode[key] = l = new List<Dictionary<string, object>>();
                    l.Add(e);
                }
            List<Vector2> Points(Dictionary<string, object> e) =>
                Arr(e.Get("geometry")).Select(p => new Vector2((float)(Num(Arr(p)[0]) - anchorX), (float)(Num(Arr(p)[1]) - anchorY))).ToList();
            // ADR 0321: decks of other roads (bridge / layer >= 1). A closure under a viaduct took the deck height from
            // RoadY and stood on the deck along its lanes (dk8-wasilkow-01: the tertiary road under DK8, w1220009817).
            var decks = new List<(Dictionary<string, object> e, List<Vector2> pts, float halfW)>();
            foreach (var e in edgeList)
            {
                var a = e.Get("attrs") as Dictionary<string, object>;
                string br = AttrStr(a, "bridge");
                if ((br == null || br == "no") && AttrNum(a, "layer") < 1f) continue;
                float w = AttrNum(a, "width");
                if (w <= 0f) w = Mathf.Max(1f, AttrNum(a, "lanes")) * 3.5f;
                decks.Add((e, Points(e), 0.5f * w));
            }
            // A single clipped edge can cross the entire tile. Each end needs its own
            // seam key, but adding a second physical barrier would block existing starts.
            IEnumerable<(Dictionary<string, object> edge, bool from)> BoundaryEnds()
            {
                foreach (var edge in edgeList)
                {
                    if (boundaryNodes.Contains(Str(edge.Get("from")))) yield return (edge, true);
                    if (boundaryNodes.Contains(Str(edge.Get("to")))) yield return (edge, false);
                }
            }
            foreach (var (e, fromB) in BoundaryEnds())
            {
                var pts = Points(e);
                if (pts.Count < 2) continue;
                if (fromB) pts.Reverse();            // now the last point is on the region edge
                float have = 0f;
                for (int i = 1; i < pts.Count; i++) have += Vector2.Distance(pts[i - 1], pts[i]);
                var cur = e;
                var chain = new HashSet<Dictionary<string, object>> { e };
                string inner = Str(e.Get(fromB ? "to" : "from"));
                for (int guard = 0; guard < 16 && have < ClosureSetbackM / 0.8f; guard++)
                {
                    if (boundaryNodes.Contains(inner) || !atNode.TryGetValue(inner, out var l) || l.Count != 2) break;
                    var next = l[0] == cur ? l[1] : l[0];
                    if (next == cur) break;
                    var np = Points(next);
                    if (np.Count < 2) break;
                    bool endsHere = Str(next.Get("to")) == inner;
                    if (!endsHere) np.Reverse();     // now np ends at the shared node
                    for (int i = 1; i < np.Count; i++) have += Vector2.Distance(np[i - 1], np[i]);
                    np.RemoveAt(np.Count - 1);
                    pts.InsertRange(0, np);
                    inner = Str(next.Get(endsHere ? "from" : "to"));
                    cur = next;
                    chain.Add(next);
                }
                var attrs = e.Get("attrs") as Dictionary<string, object>;
                float width = AttrNum(attrs, "width");
                if (width <= 0f) width = Mathf.Max(1f, AttrNum(attrs, "lanes")) * 3.5f;
                string hw = AttrStr(attrs, "highway") ?? "road";
                string nm = AttrStr(attrs, "name");

                Vector2 edgePt = pts[pts.Count - 1];
                if (WorldBoundary.InsideDistance(min, max, edgePt.x, edgePt.y) > 5f) continue;   // not actually on the edge
                Vector2 edgeDir = (edgePt - pts[pts.Count - 2]).normalized;
                // Walk back along the polyline by the setback (short edges: 80 % of their length).
                float total = 0f;
                for (int i = 1; i < pts.Count; i++) total += Vector2.Distance(pts[i - 1], pts[i]);
                float back = Mathf.Min(SetbackFor(setbacks, edgePt), total * 0.8f);
                float clamped = Mathf.Clamp(width, 3f, 16f);
                var (cp, cd) = PointBack(pts, edgePt, edgeDir, back);
                // ADR 0321: not under a deck of another road - slide towards the edge (then inwards) in 2 m steps
                // until the whole barrier row clears the deck (half deck + half row + 2 m, WORKING_VALUE)
                bool Under(float b) { var q = PointBack(pts, edgePt, edgeDir, b); return UnderDeck(q.p, q.d, decks, chain, ClosureSpan(clamped)); }
                if (Under(back))
                {
                    float best = -1f;
                    for (float b = back - 2f; b >= MinClosureSetbackM && best < 0f; b -= 2f)
                        if (!Under(b)) best = b;
                    for (float b = back + 2f; b <= total * 0.8f && best < 0f; b += 2f)
                        if (!Under(b)) best = b;
                    if (best >= 0f) (cp, cd) = PointBack(pts, edgePt, edgeDir, best);
                }
                // Neighbouring graphs split the same way at different interior nodes.
                // Keep the original EPSG:2180 doubles, before local float conversion.
                var way = (e.Get("id") as string)?.Split(':')[0];
                var geometry = Arr(e.Get("geometry"));
                var cut = Arr(geometry[fromB ? 0 : geometry.Count - 1]);
                exits.Add(new RoadExit { edgeEN = edgePt, edgeDir = edgeDir, closureEN = cp, closureDir = cd,
                    graphOnly = !fromB && boundaryNodes.Contains(Str(e.Get("from"))),
                    seamKey = way != null && way.StartsWith("w") && long.TryParse(way.Substring(1), out _)
                        ? FormattableString.Invariant($"{way}/{Num(cut[0]):R}/{Num(cut[1]):R}") : null,
                    exitSide = Streaming.EdgeSides.NearestSide(edgePt.x, edgePt.y, min.x, min.y, max.x, max.y),
                    width = clamped, road = Sanitize(nm ?? hw) });
            }
            return exits;
        }

        /// <summary>Point and road direction (towards the edge) <paramref name="back"/> m before the edge end of
        /// <paramref name="pts"/> (the last point is on the edge).</summary>
        static (Vector2 p, Vector2 d) PointBack(List<Vector2> pts, Vector2 edgePt, Vector2 edgeDir, float back)
        {
            float acc = 0f;
            for (int i = pts.Count - 1; i > 0; i--)
            {
                float seg = Vector2.Distance(pts[i - 1], pts[i]);
                if (acc + seg >= back && seg > 1e-3f)
                {
                    float t = (back - acc) / seg;
                    return (Vector2.Lerp(pts[i], pts[i - 1], t), (pts[i] - pts[i - 1]).normalized);
                }
                acc += seg;
            }
            return (edgePt, edgeDir);
        }

        /// <summary>ADR 0321: true when a closure row of <paramref name="span"/> m centred at <paramref name="p"/> would
        /// stand under (or on) the deck of a bridge edge that is not part of its own road chain and CROSSES its road
        /// (more than 30 deg to <paramref name="dir"/>): the bridge of the twin carriageway alongside is not a deck
        /// over the road (bialystok-industrial-c, Maczka west edge: w262140922 12 m beside w23982184).</summary>
        static bool UnderDeck(Vector2 p, Vector2 dir, List<(Dictionary<string, object> e, List<Vector2> pts, float halfW)> decks,
            HashSet<Dictionary<string, object>> chain, float span)
        {
            foreach (var (e, dp, halfW) in decks)
            {
                if (chain.Contains(e) || dp.Count < 2) continue;
                float clear = halfW + 0.5f * span + 2f;
                for (int i = 1; i < dp.Count; i++)
                {
                    Vector2 sd = dp[i] - dp[i - 1];
                    if (sd.sqrMagnitude < 1e-6f || Mathf.Abs(Vector2.Dot(sd.normalized, dir)) > 0.866f) continue;
                    if (PointSegmentDistance(p, dp[i - 1], dp[i]) < clear) return true;
                }
            }
            return false;
        }

        static float PointSegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float l2 = ab.sqrMagnitude;
            float t = l2 < 1e-9f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
            return Vector2.Distance(p, a + t * ab);
        }

        /// <summary>Authored closure setbacks of a region, next to its roads.graph.json (ADR 0295, review 2026-11-18 P1-3).</summary>
        public const string SetbackOverridesFile = "world_edge.authored.json";
        /// <summary>An authored setback is never shorter than this [m]: the barrier row and its collider stay inside the
        /// drivable rectangle with room for the board posts. WORKING_VALUE.</summary>
        public const float MinClosureSetbackM = 8f;

        public struct SetbackOverride
        {
            public Vector2 nearEN;     // region-local point (E, N) near the place where the road crosses the region edge
            public float radiusM, setbackM;
            public string id;
        }

        /// <summary>
        /// Reads <c>Data/Regions/&lt;id&gt;/world_edge.authored.json</c>: <c>{"closures": [{"id", "near_en": [e, n],
        /// "radius_m", "setback_m", "reason"}]}</c>. An entry moves the closure of every road that crosses the region
        /// edge within radius_m of near_en to setback_m inside the edge (clamped to
        /// [<see cref="MinClosureSetbackM"/>, <see cref="ClosureSetbackM"/>]). Why: the default 60 m puts the barrier
        /// row of a road that leaves the tile 80-100 m beyond a junction into that junction (Knyszyn, roundabout
        /// DK65 / DW671: a red-white barrier across the DK65 arm in the town). The closure stays - with its collider
        /// and the "Koniec mapy" rectangle untouched - only nearer to the edge. A missing file = no overrides. Pure.
        /// </summary>
        public static List<SetbackOverride> ReadSetbackOverrides(string path)
        {
            var list = new List<SetbackOverride>();
            if (!File.Exists(path)) return list;
            var root = Obj(Parse(File.ReadAllText(path)));
            if (root.Get("closures") == null) return list;
            foreach (var co in Arr(root.Get("closures")))
            {
                var c = Obj(co);
                var en = Arr(c.Get("near_en"));
                list.Add(new SetbackOverride
                {
                    nearEN = new Vector2((float)Num(en[0]), (float)Num(en[1])),
                    radiusM = (float)Num(c.Get("radius_m")),
                    setbackM = Mathf.Clamp((float)Num(c.Get("setback_m")), MinClosureSetbackM, ClosureSetbackM),
                    id = Str(c.Get("id")),
                });
            }
            return list;
        }

        /// <summary>Setback of the closure of a road that crosses the region edge at <paramref name="edgeEN"/> [m].</summary>
        public static float SetbackFor(IList<SetbackOverride> overrides, Vector2 edgeEN)
        {
            float best = ClosureSetbackM, bestD = float.MaxValue;
            if (overrides == null) return best;
            foreach (var o in overrides)
            {
                float d = Vector2.Distance(o.nearEN, edgeEN);
                if (d <= o.radiusM && d < bestD) { bestD = d; best = o.setbackM; }
            }
            return best;
        }

        /// <summary>One closure per road exit, on the road axis at the setback point, y = 0 (the caller sets the road height).</summary>
        public static List<WorldBoundary.Closure> PlanClosures(IList<RoadExit> exits)
        {
            var list = new List<WorldBoundary.Closure>(exits.Count);
            foreach (var ex in exits)
            {
                Vector2 d = ex.closureEN == ex.edgeEN ? ex.edgeDir : ex.closureDir;
                list.Add(new WorldBoundary.Closure
                {
                    localPos = new Vector3(ex.closureEN.x, 0f, ex.closureEN.y),
                    headingDeg = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg,
                    exitSide = ex.exitSide,
                    seamKey = ex.seamKey,
                    widthM = ex.width, road = ex.road,
                });
            }
            return list;
        }

        /// <summary>
        /// Graph closures of a committed region without a scene (y = 0, not yet resolved): anchor from region.yaml, edge
        /// rectangle from the bbox of roads.graph.json (the same rectangle as the union of the chunks). For the
        /// EditMode duplicate test (ADR 0169).
        /// </summary>
        public static List<WorldBoundary.Closure> PlanRegionClosures(string region) => PlanClosures(RegionEnds(region, false));

        public static List<WorldBoundary.Closure> PlanRegionGraphCuts(string region) => PlanClosures(RegionEnds(region, true));

        static List<RoadExit> RegionEnds(string region, bool allCuts)
        {
            string path = GraphPath(region);
            RegionImporter.ReadAnchor(File.ReadAllLines(Path.Combine(Path.GetDirectoryName(path), "region.yaml")), out double ax, out double ay, out _);
            var bbox = Arr(Obj(Parse(File.ReadAllText(path))).Get("bbox"));
            var min = new Vector2((float)(Num(bbox[0]) - ax), (float)(Num(bbox[1]) - ay));
            var max = new Vector2((float)(Num(bbox[2]) - ax), (float)(Num(bbox[3]) - ay));
            return allCuts ? ReadBoundaryEnds(path, ax, ay, min, max) : ReadExits(path, ax, ay, min, max);
        }

        static float AttrNum(Dictionary<string, object> attrs, string key)
        {
            if (attrs?.Get(key) is Dictionary<string, object> a && a.Get("v") != null)
            {
                try { return (float)Num(a.Get("v")); } catch (Exception) { return 0f; }
            }
            return 0f;
        }

        static string AttrStr(Dictionary<string, object> attrs, string key) =>
            attrs?.Get(key) is Dictionary<string, object> a ? a.Get("v") as string : null;

        static string Sanitize(string s)
        {
            var chars = s.Where(ch => char.IsLetterOrDigit(ch) || ch == '_').Take(24).ToArray();
            return chars.Length > 0 ? new string(chars) : "road";
        }

        // ------------------------------------------------------------------------------------------------ heights
        /// <summary>Road collision of THIS region, with its terrain as fallback. Returns a region-local elevation.</summary>
        public static bool RoadY(Transform root, Vector2 en, out float localY)
        {
            Vector3 w = root.TransformPoint(new Vector3(en.x, 0f, en.y));
            var hits = Physics.RaycastAll(new Vector3(w.x, root.position.y + 600f, w.z), Vector3.down, 1200f, ~0, QueryTriggerInteraction.Ignore);
            int priority = 0;
            localY = float.NegativeInfinity;
            foreach (var h in hits)
            {
                int candidate = Streaming.EdgeClosureRules.HeightPriority(h.collider.name,
                    h.collider.transform.IsChildOf(root), h.normal.y);
                Streaming.EdgeClosureRules.ConsiderHeight(candidate, root.InverseTransformPoint(h.point).y, ref priority, ref localY);
            }
            return priority > 0;
        }

        /// <summary>Terrain height (col_terrain; else the lowest collider) at a region-local point.</summary>
        static float TerrainY(Transform root, Vector2 en, float fallback)
        {
            Vector3 w = root.TransformPoint(new Vector3(en.x, 0f, en.y));
            var hits = Physics.RaycastAll(new Vector3(w.x, root.position.y + 600f, w.z), Vector3.down, 1200f, ~0, QueryTriggerInteraction.Ignore);
            if (hits.Length == 0) return fallback;
            float terrain = float.NaN, lowest = float.PositiveInfinity;
            foreach (var h in hits)
            {
                if (!h.collider.transform.IsChildOf(root)) continue;
                if (h.collider.name == "col_terrain") terrain = h.point.y;
                if (h.point.y < lowest) lowest = h.point.y;
            }
            float y = float.IsNaN(terrain) ? lowest : terrain;
            return float.IsInfinity(y) ? fallback : root.InverseTransformPoint(new Vector3(w.x, y, w.z)).y;
        }

        // ------------------------------------------------------------------------------------------------ apron
        /// <summary>ADR 0298: terrain ground masks along the four tile edges, linearly interpolated along each edge from the
        /// vertices of the imported terrain band of this tier (null when the region has none).</summary>
        static Func<Vector2, Color32?> BorderMaskSampler(RegionImporter.Result r, string tier, Vector2 min, Vector2 max)
        {
            var sides = new List<(float t, Color32 c)>[4];   // 0 S (t = E), 1 E (t = N), 2 N (t = E), 3 W (t = N)
            for (int s = 0; s < 4; s++) sides[s] = new List<(float, Color32)>();
            const float tol = 0.3f;
            foreach (var ch in r.Chunks)
            {
                if (!ch.Layers.TryGetValue(tier, out var layers)) continue;
                bool touches = ch.Min.x <= min.x + tol || ch.Min.y <= min.y + tol || ch.Max.x >= max.x - tol || ch.Max.y >= max.y - tol;
                if (!touches) continue;
                foreach (var l in layers)
                {
                    if (l.Node != "terrain_band" || l.Mesh == null) continue;
                    var v = l.Mesh.vertices;
                    var c = l.Mesh.colors32;
                    if (c == null || c.Length != v.Length) continue;
                    for (int i = 0; i < v.Length; i++)
                    {
                        float x = v[i].x, z = v[i].z;
                        if (x < min.x - tol || x > max.x + tol || z < min.y - tol || z > max.y + tol) continue;
                        if (Mathf.Abs(z - min.y) < tol) sides[0].Add((x, c[i]));
                        if (Mathf.Abs(x - max.x) < tol) sides[1].Add((z, c[i]));
                        if (Mathf.Abs(z - max.y) < tol) sides[2].Add((x, c[i]));
                        if (Mathf.Abs(x - min.x) < tol) sides[3].Add((z, c[i]));
                    }
                }
            }
            int total = 0;
            for (int s = 0; s < 4; s++) { sides[s].Sort((a, b) => a.t.CompareTo(b.t)); total += sides[s].Count; }
            if (total == 0) return null;
            Color32? At(List<(float t, Color32 c)> list, float t)
            {
                if (list.Count == 0) return null;
                int hi = list.FindIndex(e => e.t >= t);
                if (hi < 0) return list[list.Count - 1].c;
                if (hi == 0) return list[0].c;
                var a = list[hi - 1]; var b = list[hi];
                return Color32.Lerp(a.c, b.c, b.t > a.t ? (t - a.t) / (b.t - a.t) : 0f);
            }
            return p =>
            {
                if (Mathf.Abs(p.y - min.y) < 0.5f) return At(sides[0], p.x);
                if (Mathf.Abs(p.x - max.x) < 0.5f) return At(sides[1], p.y);
                if (Mathf.Abs(p.y - max.y) < 0.5f) return At(sides[2], p.x);
                if (Mathf.Abs(p.x - min.x) < 0.5f) return At(sides[3], p.y);
                return null;
            };
        }

        static Color32 ApronMask(Vector2 p, float d, bool shoulder = false)
        {
            byte r = shoulder ? (byte)12 : (byte)255;
            // ADR 0298: rural tiles - arable farmland flag (B = 1), no forest litter / urban soil zones of region C
            if (s_FarmApron) return new Color32(r, 0, 255, 0);
            float n1 = 0.5f + 0.5f * Mathf.Sin(p.x * 0.013f + p.y * 0.009f) * Mathf.Cos(p.y * 0.017f - p.x * 0.011f);
            float n2 = 0.5f + 0.5f * Mathf.Sin(p.x * 0.031f - p.y * 0.023f);
            // Forest floor needle/leaf litter in the northern/north-western forest belts (Las Pietrasze, Las Bacieczki)
            float forestZone = Mathf.Clamp01((p.y - 320f) / 450f);
            if (p.x < -550f && p.y > -100f) forestZone = Mathf.Max(forestZone, 0.65f * Mathf.Clamp01((p.y + 100f) / 350f));
            float gF = forestZone * Mathf.Lerp(0.45f, 0.88f, n1) * Mathf.Clamp01((d + 15f) / 90f);
            // Unmown dry meadow grass across open verges and outer fields
            float bF = Mathf.Lerp(0.35f, 0.82f, n2) * (1f - 0.45f * gF);
            // Bare soil / urban earth patches in southern & eastern built-up/industrial corridors
            float urbanZone = Mathf.Clamp01((-p.y - 250f) / 500f);
            if (p.x > 550f && p.y < 300f) urbanZone = Mathf.Max(urbanZone, 0.75f);
            float aF = urbanZone * Mathf.Lerp(0.15f, 0.48f, n1 * n2) * Mathf.Clamp01(d / 60f);
            return new Color32(
                r,
                (byte)Mathf.Clamp(Mathf.RoundToInt(gF * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(bF * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(aF * 255f), 0, 255));
        }

        static float[] SmoothPerimeterHeights(List<Vector2> points, float[] heights, out float mean)
        {
            // Corner fans duplicate a position for topology, not extra terrain samples.
            // Match Python BorderElevation's uniformly sampled, circular perimeter.
            var ids = new Dictionary<Vector2, int>(points.Count);
            var unique = new List<float>(points.Count);
            var sample = new int[points.Count];
            mean = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                if (!ids.TryGetValue(points[i], out int id))
                {
                    id = unique.Count;
                    ids.Add(points[i], id);
                    unique.Add(heights[i]);
                    mean += heights[i];
                }
                sample[i] = id;
            }
            var result = new float[points.Count];
            int count = unique.Count;
            if (count == 0) return result;
            mean /= count;
            int win = Mathf.Min(6, Mathf.Max(1, count / 16));
            var smooth = new float[count];
            for (int i = 0; i < count; i++)
            {
                float sum = 0f;
                for (int dj = -win; dj <= win; dj++) sum += unique[(i + dj + count) % count];
                smooth[i] = sum / (2 * win + 1);
            }
            for (int i = 0; i < points.Count; i++) result[i] = smooth[sample[i]];
            return result;
        }

        static void BuildApron(Mesh mesh, Transform root, Vector2 min, Vector2 max, List<(Vector3 start, Vector2 dir, float width)> stubs)
        {
            // Perimeter samples, counter-clockwise seen from above: south side (west to east), SE corner fan, east side, ...
            var basePt = new List<Vector2>(); var normal = new List<Vector2>();
            Vector2[] corners = { new Vector2(min.x, min.y), new Vector2(max.x, min.y), new Vector2(max.x, max.y), new Vector2(min.x, max.y) };
            Vector2[] normals = { new Vector2(0f, -1f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(-1f, 0f) };
            const int fan = 4;
            for (int s = 0; s < 4; s++)
            {
                Vector2 a = corners[s], b = corners[(s + 1) % 4];
                int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(a, b) / SampleStepM));
                for (int i = 0; i <= n; i++) { basePt.Add(Vector2.Lerp(a, b, i / (float)n)); normal.Add(normals[s]); }
                Vector2 n0 = normals[s], n1 = normals[(s + 1) % 4];
                for (int k = 1; k < fan; k++) { basePt.Add(b); normal.Add(Vector2.Lerp(n0, n1, k / (float)fan).normalized); }
            }
            int np = basePt.Count, nr = k_RingDist.Length;
            var height = new float[np];
            float last = 0f;
            for (int i = 0; i < np; i++)
            {
                Vector2 inside = basePt[i] - normal[i] * 0.75f;
                inside.x = Mathf.Clamp(inside.x, min.x + 0.75f, max.x - 0.75f);
                inside.y = Mathf.Clamp(inside.y, min.y + 0.75f, max.y - 0.75f);
                height[i] = last = TerrainY(root, inside, last);
            }
            var smoothHeight = SmoothPerimeterHeights(basePt, height, out float mean);
            float ApronHeightAt(float z0, float zSm, float d)
            {
                float s1 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / 220f));
                float s2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - 220f) / 1400f));
                float zNear = Mathf.Lerp(z0, zSm - 0.15f, s1);
                float zFar = zSm - 0.25f + 0.08f * (mean - zSm);
                return Mathf.Lerp(zNear, zFar, s2);
            }

            var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color32>();
            var grass = new List<int>(); var asphalt = new List<int>();
            for (int i = 0; i < np; i++)
                for (int k = 0; k < nr; k++)
                {
                    float d = k_RingDist[k];
                    Vector2 p = basePt[i] + normal[i] * d;
                    // Inner ring tucked under the terrain border; far rings ease locally without pulling valleys uphill,
                    // matching BorderElevation.z_at_eff in tools/worldgen/streetscape/far_field.py.
                    float y = k == 0
                        ? height[i] - 0.6f
                        : k == 1
                            ? height[i] - 0.04f
                            : ApronHeightAt(height[i], smoothHeight[i], d);
                    pos.Add(new Vector3(p.x, y, p.y));
                    nrm.Add(Vector3.up);
                    uv.Add(p);
                    var mc = ApronMask(p, Mathf.Max(0f, d));
                    if (s_BorderMask != null && s_BorderMask(basePt[i]) is Color32 bc)
                    {
                        // ADR 0298: a field crossing the edge keeps its BDOT kind (grassland 0.90 / arable 1.00 flag) out
                        // into the apron, so the mosaic palette does not switch at the seam.
                        // ADR 0334 r3: tiles rebuilt with the new contract flag grassland as 0.00 (<= 8 / 255 here;
                        // every other ground keeps >= 0.07 = 18 / 255)
                        if (s_FarmApron && (bc.b >= 219 || bc.b <= 8)) mc.b = bc.b;
                        if (d <= BorderBlendM) mc = Color32.Lerp(bc, mc, Mathf.Clamp01(d / BorderBlendM));   // the terrain's own masks at the edge
                    }
                    col.Add(mc);
                }
            for (int i = 0; i < np; i++)
            {
                int j = (i + 1) % np;
                for (int k = 0; k + 1 < nr; k++)
                {
                    int a = i * nr + k, b = j * nr + k, c = j * nr + k + 1, d = i * nr + k + 1;
                    grass.Add(a); grass.Add(b); grass.Add(d);
                    grass.Add(b); grass.Add(c); grass.Add(d);
                }
            }

            // ADR 0121: a diagonal exit crosses several perimeter height profiles. Sampling only the
            // profile at its starting point buried the southbound road under the adjacent apron.
            // Interpolate the actual already-triangulated apron, before adding any road shoulders.
            int apronIndexCount = grass.Count;
            float ApronSurfaceAt(Vector2 p, float fallback)
            {
                for (int t = 0; t < apronIndexCount; t += 3)
                {
                    Vector3 a = pos[grass[t]], b = pos[grass[t + 1]], c = pos[grass[t + 2]];
                    float bx = b.x - a.x, bz = b.z - a.z, cx = c.x - a.x, cz = c.z - a.z;
                    float det = bx * cz - bz * cx;
                    if (Mathf.Abs(det) < 1e-6f) continue;
                    float px = p.x - a.x, pz = p.y - a.z;
                    float u = (px * cz - pz * cx) / det;
                    float v = (bx * pz - bz * px) / det;
                    if (u >= -1e-5f && v >= -1e-5f && u + v <= 1.00001f)
                        return a.y + u * (b.y - a.y) + v * (c.y - a.y);
                }
                return fallback;
            }

            // Road stubs: asphalt strip on a low embankment graded smoothly onto the local apron surface.
            foreach (var (start, dir, width) in stubs)
            {
                Vector2 side = new Vector2(dir.y, -dir.x);   // right of the travel direction
                const int seg = 12;
                float hw = width * 0.5f + 0.75f;             // carriageway + hard strip
                int bestIdx = 0;
                float bestDist = float.MaxValue;
                for (int i = 0; i < np; i++)
                {
                    float dd = Vector2.Distance(basePt[i], new Vector2(start.x, start.z));
                    if (dd < bestDist) { bestDist = dd; bestIdx = i; }
                }
                float stubZSm = smoothHeight[bestIdx];
                int v0 = pos.Count;
                for (int s = 0; s <= seg; s++)
                {
                    float d = StubLengthM * s / seg;
                    Vector2 c = new Vector2(start.x, start.z) + dir * d;
                    float profileY = ApronHeightAt(start.y, stubZSm, d);
                    float apronY = Mathf.Max(ApronSurfaceAt(c - side * hw, profileY),
                                             ApronSurfaceAt(c + side * hw, profileY));
                    float crownY = Mathf.Lerp(start.y + 0.03f, apronY + 0.14f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / 120f)));
                    crownY = Mathf.Max(crownY, apronY + 0.04f);
                    float toeY = apronY - 0.35f;
                    // cross-section: toe left, edge left, edge right, toe right
                    float[] off = { -hw - 4.5f, -hw, hw, hw + 4.5f };
                    float[] ys = { toeY, crownY, crownY, toeY };
                    for (int q = 0; q < 4; q++)
                    {
                        Vector2 p = c + side * off[q];
                        pos.Add(new Vector3(p.x, ys[q], p.y));
                        nrm.Add(Vector3.up);
                        uv.Add(new Vector2(off[q], d));
                        col.Add(ApronMask(p, d, shoulder: q == 1 || q == 2));
                    }
                }
                // A coarse asphalt segment can cross a break in the apron slope between its stations.
                // Lift its two station edges just enough to clear that break, retaining the same topology.
                for (int s = 0; s < seg; s++)
                {
                    int a = v0 + s * 4, b = a + 4;
                    float lift = 0f;
                    for (int step = 0; step <= 8; step++)
                        for (int lane = 0; lane <= 2; lane++)
                        {
                            float t = step / 8f, across = lane / 2f;
                            Vector3 p = Vector3.Lerp(Vector3.Lerp(pos[a + 1], pos[a + 2], across),
                                                     Vector3.Lerp(pos[b + 1], pos[b + 2], across), t);
                            lift = Mathf.Max(lift, ApronSurfaceAt(new Vector2(p.x, p.z), p.y - 0.04f) + 0.04f - p.y);
                        }
                    if (lift > 0f)
                        foreach (int index in new[] { a + 1, a + 2, b + 1, b + 2 })
                            pos[index] += Vector3.up * lift;
                }
                for (int s = 0; s < seg; s++)
                {
                    int a = v0 + s * 4, b = v0 + (s + 1) * 4;
                    Quad(grass, a, b, b + 1, a + 1);
                    Quad(asphalt, a + 1, b + 1, b + 2, a + 2);
                    Quad(grass, a + 2, b + 2, b + 3, a + 3);
                }
            }

            mesh.Clear();
            mesh.indexFormat = pos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(pos); mesh.SetNormals(nrm); mesh.SetUVs(0, uv); mesh.SetColors(col);
            // WorldPBR _ROADWEAR contract: (-1, 5) means no measured lane-wear data.
            // Missing UV1 becomes (0, 0), incorrectly treating the entire continuation as a dirty gutter.
            mesh.SetUVs(1, Enumerable.Repeat(new Vector2(-1f, 5f), pos.Count).ToList());
            mesh.subMeshCount = 2;
            mesh.SetTriangles(grass, 0); mesh.SetTriangles(asphalt, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }

        /// <summary>Quad a-b-c-d with a→b along the travel direction and a→d to the right: faces up (Unity clockwise front faces).</summary>
        static void Quad(List<int> tris, int a, int b, int c, int d)
        {
            tris.Add(a); tris.Add(b); tris.Add(d);
            tris.Add(b); tris.Add(c); tris.Add(d);
        }

        // ------------------------------------------------------------------------------------------------ closure
        /// <summary>Closures closer than this (centre to centre, single linkage) share one render mesh [m]. WORKING_VALUE.</summary>
        public const float ClosureGroupLinkM = 150f;
        /// <summary>Carriageways at least this wide get the B-1 sign on the barrier [m]; narrower service roads only the boards.</summary>
        public const float ClosureSignMinWidthM = 5.5f;

        // Linear albedos (COLOR_0 of Kamion/World Surface _FAR_FACADE; alpha 0 = no window grid).
        // ADR 0169: the boards and the B-1 face are the same retroreflective sheeting as every other sign of the world,
        // so they take the sign atlas colours of tools/worldgen/streetscape/signs.py (WHITE 245/245/242, RED 196/30/36
        // sRGB = linear 0.913/0.913/0.888 and 0.552/0.013/0.018) instead of their own guess (r6d: 0.80 and 0.52/0.035/0.030,
        // before that the chimney paint 0.62). The legal colour boxes of the sheeting (zalacznik nr 1 / nr 4 to the
        // regulation of 3 July 2003, Dz.U. 2019 poz. 2311) were not read for this change: UNVERIFIED.
        static readonly Color32 k_Red = Srgb(196, 30, 36), k_White = Srgb(245, 245, 242);
        static readonly Color32 k_Steel = Lin(0.40f, 0.41f, 0.42f), k_SignBack = Lin(0.30f, 0.31f, 0.32f);
        static Color32 Srgb(int r, int g, int b) =>
            Lin(Mathf.GammaToLinearSpace(r / 255f), Mathf.GammaToLinearSpace(g / 255f), Mathf.GammaToLinearSpace(b / 255f));
        static Color32 Lin(float r, float g, float b) =>
            new Color32((byte)Mathf.RoundToInt(r * 255f), (byte)Mathf.RoundToInt(g * 255f), (byte)Mathf.RoundToInt(b * 255f), 0);

        /// <summary>Single-linkage groups of closure indices (ordered by their first member), public for the EditMode test.</summary>
        public static List<List<int>> ClusterClosures(IList<WorldBoundary.Closure> closures, float linkM)
        {
            int n = closures.Count;
            var parent = Enumerable.Range(0, n).ToArray();
            int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                {
                    Vector3 a = closures[i].localPos, b = closures[j].localPos;
                    if (Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) < linkM) parent[Find(j)] = Find(i);
                }
            var byRoot = new Dictionary<int, List<int>>();
            var order = new List<List<int>>();
            for (int i = 0; i < n; i++)
            {
                int root = Find(i);
                if (!byRoot.TryGetValue(root, out var l)) { byRoot[root] = l = new List<int>(); order.Add(l); }
                l.Add(i);
            }
            return order;
        }

        /// <summary>Closures whose road directions differ by less than this are parallel for the merge [deg]. WORKING_VALUE.</summary>
        public const float ClosureMergeHeadingDeg = 25f;
        /// <summary>... and whose centres are no further apart than this along the road [m]. WORKING_VALUE.</summary>
        public const float ClosureMergeAlongM = 8f;

        /// <summary>Parallel closures no further apart than this along the road keep their rows out of each other's
        /// span (neighbouring carriageways closed a few metres apart) [m]. WORKING_VALUE.</summary>
        public const float ClosureTrimAlongM = 40f;
        /// <summary>Rows that meet at a corner end this far before the meeting point, so the boards 0.75 m in front of
        /// one row do not run through the other row [m]. WORKING_VALUE.</summary>
        public const float ClosureCornerClearM = 0.9f;
        /// <summary>Two barrier rows closer than this are the same object built twice [m] (task ADR 0169: +/- 0.5 m).</summary>
        public const float ClosureConflictM = 0.5f;

        static void Frame(WorldBoundary.Closure c, out Vector2 p, out Vector2 fwd, out Vector2 right)
        {
            float h = c.headingDeg * Mathf.Deg2Rad;
            p = new Vector2(c.localPos.x, c.localPos.z);
            fwd = new Vector2(Mathf.Sin(h), Mathf.Cos(h));
            right = new Vector2(fwd.y, -fwd.x);
        }

        /// <summary>The closure with its row cut to [lo, hi] (metres along its own row, 0 = current centre).</summary>
        static WorldBoundary.Closure WithRow(WorldBoundary.Closure c, float lo, float hi)
        {
            Frame(c, out _, out _, out Vector2 right);
            float mid = (lo + hi) * 0.5f;
            c.localPos += new Vector3(right.x, 0f, right.y) * mid;
            c.spanM = Mathf.Max(hi - lo, 1f);
            return c;
        }

        /// <summary>
        /// The one list of closures of a region (ADR 0169) - runtime data, colliders and visible meshes all use it:
        /// 1. <see cref="MergeOverlappingClosures"/>: a carriageway and its slip lane become one closure;
        /// 2. parallel closures a few metres further along (the two carriageways of one road, closed
        ///    <see cref="ClosureTrimAlongM"/> or less apart): where the rows would reach into each other's span across
        ///    the median, both end at the middle of the overlap;
        /// 3. crossing closures (two roads leaving one junction next to the edge): the rows are cut where they cross and
        ///    each keeps the part with its own road, so they meet in a corner instead of running through each other.
        ///    Only when each road axis is in front of the other row - then the two kept parts are exactly the border
        ///    of the area the driver can be in. Otherwise nothing is cut (and <see cref="FindClosureConflicts"/> reports it).
        /// The input list is not modified. Public for the EditMode test.
        /// </summary>
        public static List<WorldBoundary.Closure> ResolveClosures(IList<WorldBoundary.Closure> closures)
        {
            var list = MergeOverlappingClosures(closures);
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                {
                    WorldBoundary.Closure a = list[i], b = list[j];
                    Frame(a, out Vector2 pa, out Vector2 fa, out Vector2 ra);
                    Frame(b, out Vector2 pb, out Vector2 fb, out Vector2 rb);
                    float ha = ClosureSpan(a) * 0.5f, hb = ClosureSpan(b) * 0.5f;
                    Vector2 d = pb - pa;
                    if (Mathf.Abs(Mathf.DeltaAngle(a.headingDeg, b.headingDeg)) <= ClosureMergeHeadingDeg)
                    {
                        float lat = Vector2.Dot(d, ra), along = Vector2.Dot(d, fa);
                        float over = ha + hb - Mathf.Abs(lat);
                        if (Mathf.Abs(along) > ClosureTrimAlongM || over <= 0f) continue;
                        float cut = Mathf.Min(over * 0.5f, Mathf.Min(ha, hb));
                        // b lies on the +right side of a when lat > 0: a loses its +right end, b its end towards a.
                        list[i] = lat > 0f ? WithRow(a, -ha, ha - cut) : WithRow(a, -ha + cut, ha);
                        list[j] = Vector2.Dot(-d, rb) > 0f ? WithRow(b, -hb, hb - cut) : WithRow(b, -hb + cut, hb);
                        continue;
                    }
                    // Crossing rows: pa + ra * s = pb + rb * t.
                    float den = ra.x * rb.y - ra.y * rb.x;
                    if (Mathf.Abs(den) < 1e-4f) continue;
                    float s = (d.x * rb.y - d.y * rb.x) / den, t = (d.x * ra.y - d.y * ra.x) / den;
                    if (Mathf.Abs(s) > ha + ClosureConflictM || Mathf.Abs(t) > hb + ClosureConflictM) continue;   // rows do not meet
                    bool bBeforeA = Vector2.Dot(d, fa) < 0f, aBeforeB = Vector2.Dot(-d, fb) < 0f;
                    if (!bBeforeA || !aBeforeB) continue;
                    list[i] = s > 0f ? WithRow(a, -ha, Mathf.Max(s - ClosureCornerClearM, -ha + 1f)) : WithRow(a, Mathf.Min(s + ClosureCornerClearM, ha - 1f), ha);
                    list[j] = t > 0f ? WithRow(b, -hb, Mathf.Max(t - ClosureCornerClearM, -hb + 1f)) : WithRow(b, Mathf.Min(t + ClosureCornerClearM, hb - 1f), hb);
                }
            return list;
        }

        /// <summary>
        /// Duplicate detector (ADR 0169): pairs of closures whose barrier rows (segments of <see cref="ClosureSpan(WorldBoundary.Closure)"/>
        /// across the road) come closer than <see cref="ClosureConflictM"/> - the same kind of object at the same place.
        /// Empty for a resolved list. Public for the EditMode test.
        /// </summary>
        public static List<(int a, int b, float gapM)> FindClosureConflicts(IList<WorldBoundary.Closure> closures)
        {
            var found = new List<(int, int, float)>();
            for (int i = 0; i < closures.Count; i++)
                for (int j = i + 1; j < closures.Count; j++)
                {
                    Frame(closures[i], out Vector2 pa, out _, out Vector2 ra);
                    Frame(closures[j], out Vector2 pb, out _, out Vector2 rb);
                    float ha = ClosureSpan(closures[i]) * 0.5f, hb = ClosureSpan(closures[j]) * 0.5f;
                    float gap = SegmentDistance(pa - ra * ha, pa + ra * ha, pb - rb * hb, pb + rb * hb);
                    if (gap < ClosureConflictM) found.Add((i, j, gap));
                }
            return found;
        }

        static float PointSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 1e-9f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        static float SegmentDistance(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1)
        {
            Vector2 r = a1 - a0, q = b1 - b0;
            float den = r.x * q.y - r.y * q.x;
            if (Mathf.Abs(den) > 1e-9f)
            {
                Vector2 d = b0 - a0;
                float s = (d.x * q.y - d.y * q.x) / den, t = (d.x * r.y - d.y * r.x) / den;
                if (s >= 0f && s <= 1f && t >= 0f && t <= 1f) return 0f;
            }
            return Mathf.Min(Mathf.Min(PointSegment(a0, b0, b1), PointSegment(a1, b0, b1)), Mathf.Min(PointSegment(b0, a0, a1), PointSegment(b1, a0, a1)));
        }

        /// <summary>
        /// Parallel closures whose barrier spans overlap (ADR 0141 r6d) - a carriageway and its slip lane, both cut by
        /// the region edge - become one closure over the union of the two spans, in the frame of the wider road, with
        /// the road width of the wider one. One barrier row, one collider, one set of signs and lights per
        /// carriageway. Carriageways separated by a median (spans do not overlap) and crossing roads stay separate.
        /// The input list is not modified. Public for the EditMode test.
        /// </summary>
        public static List<WorldBoundary.Closure> MergeOverlappingClosures(IList<WorldBoundary.Closure> closures)
        {
            var list = closures.ToList();
            for (bool merged = true; merged;)
            {
                merged = false;
                for (int i = 0; i < list.Count && !merged; i++)
                    for (int j = i + 1; j < list.Count && !merged; j++)
                    {
                        // a = the wider road: its frame, name, width and height are kept.
                        WorldBoundary.Closure a = list[i].widthM >= list[j].widthM ? list[i] : list[j];
                        WorldBoundary.Closure b = list[i].widthM >= list[j].widthM ? list[j] : list[i];
                        if (a.exitSide != Streaming.TileSide.None && b.exitSide != Streaming.TileSide.None && a.exitSide != b.exitSide) continue;
                        if (Mathf.Abs(Mathf.DeltaAngle(a.headingDeg, b.headingDeg)) > ClosureMergeHeadingDeg) continue;
                        Frame(a, out Vector2 pa, out Vector2 fwd, out Vector2 right);
                        Vector2 d = new Vector2(b.localPos.x, b.localPos.z) - pa;
                        float lat = Vector2.Dot(d, right), along = Vector2.Dot(d, fwd);
                        float ha = ClosureSpan(a) * 0.5f, hb = ClosureSpan(b) * 0.5f;
                        if (Mathf.Abs(along) > ClosureMergeAlongM || Mathf.Abs(lat) >= ha + hb) continue;
                        list[i] = WithRow(a, Mathf.Min(-ha, lat - hb), Mathf.Max(ha, lat + hb));
                        list.RemoveAt(j);
                        merged = true;
                    }
            }
            return list;
        }

        /// <summary>Renderer and physical closure share one independently switchable object.</summary>
        public static GameObject BuildClosureObject(Transform parent, int index, WorldBoundary.Closure closure, Mesh mesh, Material[] materials)
        {
            var go = new GameObject($"Closure_{index:00}_{closure.road}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = closure.localPos;
            go.transform.localRotation = Quaternion.Euler(0f, closure.headingDeg, 0f);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 1.25f, 0f);
            bc.size = new Vector3(ClosureSpan(closure), 2.5f, 0.6f);
            go.AddComponent<GroundSurface>().kind = SurfaceKind.Concrete;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.isStatic = true;
            return go;
        }

        public static void BuildClosureMesh(Mesh mesh, WorldBoundary.Closure closure)
        {
            closure.localPos = Vector3.zero;
            closure.headingDeg = 0f;
            BuildClosureGroupMesh(mesh, new[] { closure });
        }

        /// <summary>
        /// Render mesh of a group of closures in region-root space (ADR 0141). Each closure in its own frame: x across the
        /// road, z along the road towards the region edge, y up, origin on the road surface. A road closed for works:
        /// - a row of concrete barrier elements (2.0 m, 0.60 m base / 0.20 m top / 0.81 m high) - the physical stop,
        /// - in front of it (the side the driver arrives from, -z) a row of single wide U-20b boards;
        /// - two steady red warning lenses (U-35). U-3 guides traffic along a changed path; this row stops traffic.
        /// - on carriageways >= <see cref="ClosureSignMinWidthM"/> a B-1 "closed to all vehicles" disc (diameter
        ///   0.90 m, red rim 0.09 m, centre 1.85 m above the road: WORKING_VALUE) on the centre post.
        /// Submesh 0: concrete; submesh 1: paint, COLOR_0 = linear albedo.
        /// </summary>
        public static void BuildClosureGroupMesh(Mesh mesh, IList<WorldBoundary.Closure> closures)
        {
            const int lensSegments = 12;
            var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color32>();
            var concrete = new List<int>(); var paint = new List<int>();
            var lenses = new List<int>();
            void Paint(Color32 c) { while (col.Count < pos.Count) col.Add(c); }
            foreach (var c in closures)
            {
                int first = pos.Count;
                float span = ClosureSpan(c);
                int n = Mathf.Max(1, Mathf.CeilToInt(span / 2.0f));
                float len = span / n;
                for (int i = 0; i < n; i++)
                {
                    float x0 = -span * 0.5f + i * len + 0.03f, x1 = x0 + len - 0.06f;
                    Prism(pos, nrm, uv, concrete, x0, x1, 0.30f, 0.10f, 0f, 0.81f);
                }
                Paint(new Color32(255, 255, 255, 0));

                // Dz.U. 2019 poz. 2311, Annex 4 §11.2: 250 mm fields, red ends per module, 750–2750 mm
                // in 500 mm increments. The 1.0 m top is within the specified 0.9–1.1 m range.
                const float boardZ = -0.75f, field = 0.25f, topY = 1.00f, bottomY = 0.50f, depth = 0.03f;
                const float seam = 0.02f; // WORKING_VALUE: assembly clearance between adjacent modules
                int modules = Mathf.CeilToInt((span + seam) / (11f * field + seam));
                float clearance = seam * (modules - 1);
                int pairs = Mathf.Clamp(Mathf.FloorToInt((span - clearance - modules * 3f * field) / (2f * field)), 0, modules * 4);
                float boardLeft = -(modules * 3f * field + pairs * 2f * field + clearance) * 0.5f;
                for (int m = 0; m < modules; m++)
                {
                    int fields = 3 + 2 * (pairs / modules + (m < pairs % modules ? 1 : 0));
                    for (int i = 0; i < fields; i++)
                    {
                        float x0 = boardLeft + i * field;
                        BoardField(pos, nrm, uv, paint, x0, x0 + field, bottomY, topY, boardZ, true, i == 0, i == fields - 1);
                        BoardField(pos, nrm, uv, paint, x0, x0 + field, bottomY, topY, boardZ + depth, false, i == 0, i == fields - 1);
                        Paint(i % 2 == 0 ? k_Red : k_White);
                    }
                    boardLeft += fields * field + seam;
                }
                bool sign = c.widthM >= ClosureSignMinWidthM;
                const float signD = 0.90f, signY = 1.85f, rim = 0.09f;
                int posts = Mathf.Max(2, Mathf.CeilToInt(span / 2.5f) + 1);
                if (sign && posts % 2 == 0) posts++;   // a post on the road axis carries the sign
                for (int i = 0; i < posts; i++)
                {
                    float x = Mathf.Lerp(-span * 0.5f + 0.15f, span * 0.5f - 0.15f, i / (float)(posts - 1));
                    float top = sign && i == posts / 2 ? signY + signD * 0.5f - 0.05f : topY + 0.05f;
                    Vector3 lo = new Vector3(x - 0.03f, 0f, boardZ + 0.03f), hi = new Vector3(x + 0.03f, top, boardZ + 0.09f);
                    s_Inside = (lo + hi) * 0.5f;
                    Face(pos, nrm, uv, paint, new Vector3(lo.x, lo.y, hi.z), new Vector3(lo.x, hi.y, hi.z), new Vector3(hi.x, hi.y, hi.z), new Vector3(hi.x, lo.y, hi.z));   // +z
                    Face(pos, nrm, uv, paint, lo, new Vector3(lo.x, hi.y, lo.z), new Vector3(lo.x, hi.y, hi.z), new Vector3(lo.x, lo.y, hi.z));                             // -x
                    Face(pos, nrm, uv, paint, new Vector3(hi.x, lo.y, hi.z), hi, new Vector3(hi.x, hi.y, lo.z), new Vector3(hi.x, lo.y, lo.z));                             // +x
                    Paint(k_Steel);
                    if (i == 0 || i == posts - 1)
                    {
                        // Annex 4 §13.5: steady red. Lens diameter 200 mm follows the example in fig. 11.5.1.
                        // Height above the board and luminance are WORKING_VALUE.
                        float lampY = topY + 0.14f;
                        s_Inside = new Vector3(x, lampY, boardZ + depth + 1f);
                        Face(pos, nrm, uv, paint, new Vector3(x - 0.115f, lampY - 0.115f, boardZ + depth),
                             new Vector3(x - 0.115f, lampY + 0.115f, boardZ + depth), new Vector3(x + 0.115f, lampY + 0.115f, boardZ + depth),
                             new Vector3(x + 0.115f, lampY - 0.115f, boardZ + depth));
                        Paint(k_SignBack);
                        int centre = pos.Count;
                        pos.Add(new Vector3(x, lampY, boardZ + 0.01f)); nrm.Add(Vector3.back); uv.Add(new Vector2(0.5f, 0.5f));
                        for (int s = 0; s < lensSegments; s++)
                        {
                            float a = s * Mathf.PI * 2f / lensSegments;
                            pos.Add(pos[centre] + new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * 0.10f);
                            nrm.Add(Vector3.back); uv.Add(Vector2.zero);
                            paint.Add(centre); paint.Add(centre + 1 + s); paint.Add(centre + 1 + (s + 1) % lensSegments);
                        }
                        Paint(k_Red);
                        lenses.Add(centre);
                    }
                }
                if (sign)
                {
                    const int seg = 16;
                    float z = boardZ - 0.02f, ro = signD * 0.5f, ri = ro - rim;
                    int centre = pos.Count;
                    pos.Add(new Vector3(0f, signY, z)); nrm.Add(Vector3.back); uv.Add(new Vector2(0.5f, 0.5f));
                    for (int i = 0; i < seg; i++)
                    {
                        float a = i * Mathf.PI * 2f / seg;
                        pos.Add(new Vector3(Mathf.Sin(a) * ri, signY + Mathf.Cos(a) * ri, z)); nrm.Add(Vector3.back); uv.Add(Vector2.zero);
                    }
                    Paint(k_White);
                    int ring = pos.Count;
                    for (int i = 0; i < seg; i++)
                    {
                        float a = i * Mathf.PI * 2f / seg;
                        Vector3 d = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f);
                        pos.Add(new Vector3(0f, signY, z) + d * ri); nrm.Add(Vector3.back); uv.Add(Vector2.zero);
                        pos.Add(new Vector3(0f, signY, z) + d * ro); nrm.Add(Vector3.back); uv.Add(Vector2.zero);
                    }
                    Paint(k_Red);
                    int back = pos.Count;
                    pos.Add(new Vector3(0f, signY, z + 0.015f)); nrm.Add(Vector3.forward); uv.Add(Vector2.zero);
                    for (int i = 0; i < seg; i++)
                    {
                        float a = i * Mathf.PI * 2f / seg;
                        pos.Add(new Vector3(Mathf.Sin(a) * ro, signY + Mathf.Cos(a) * ro, z + 0.015f)); nrm.Add(Vector3.forward); uv.Add(Vector2.zero);
                    }
                    Paint(k_SignBack);
                    // Seen from -z (the driver, +x to the right) the angle runs clockwise from the top, so
                    // centre, i, i + 1 is a clockwise (front) triangle; the back disc uses the opposite order.
                    for (int i = 0; i < seg; i++)
                    {
                        int j = (i + 1) % seg;
                        paint.Add(centre); paint.Add(centre + 1 + i); paint.Add(centre + 1 + j);
                        int a0 = ring + 2 * i, a1 = ring + 2 * i + 1, b0 = ring + 2 * j, b1 = ring + 2 * j + 1;
                        paint.Add(a0); paint.Add(a1); paint.Add(b1);
                        paint.Add(a0); paint.Add(b1); paint.Add(b0);
                        paint.Add(back); paint.Add(back + 1 + j); paint.Add(back + 1 + i);
                    }
                }
                // Closure frame -> region-root space.
                var trs = Matrix4x4.TRS(c.localPos, Quaternion.Euler(0f, c.headingDeg, 0f), Vector3.one);
                for (int i = first; i < pos.Count; i++) { pos[i] = trs.MultiplyPoint3x4(pos[i]); nrm[i] = trs.MultiplyVector(nrm[i]); }
            }
            mesh.Clear();
            mesh.indexFormat = pos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(pos); mesh.SetNormals(nrm); mesh.SetUVs(0, uv); mesh.SetColors(col);
            var flags = new Vector2[pos.Count];
            foreach (int centre in lenses)
                for (int i = centre; i <= centre + lensSegments; i++) flags[i] = new Vector2(-8f, 0f);
            mesh.SetUVs(1, flags);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(concrete, 0); mesh.SetTriangles(paint, 1);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }

        static void BoardField(List<Vector3> pos, List<Vector3> nrm, List<Vector2> uv, List<int> tris,
            float left, float right, float bottom, float top, float z, bool front, bool roundLeft, bool roundRight)
        {
            if (!roundLeft && !roundRight)
            {
                s_Inside = new Vector3((left + right) * 0.5f, (bottom + top) * 0.5f, z + (front ? 1f : -1f));
                Face(pos, nrm, uv, tris, new Vector3(left, bottom, z), new Vector3(left, top, z),
                    new Vector3(right, top, z), new Vector3(right, bottom, z));
                return;
            }

            const float radius = 0.03f, diagonal = radius * 0.70710678f; // R30 in fig. 11.2.1b
            int first = pos.Count;
            void Point(float x, float y)
            {
                pos.Add(new Vector3(x, y, z));
                nrm.Add(front ? Vector3.back : Vector3.forward);
                uv.Add(new Vector2((x - left) / (right - left), (y - bottom) / (top - bottom)));
            }
            if (roundLeft)
            {
                Point(left + radius, bottom);
                Point(left + radius - diagonal, bottom + radius - diagonal);
                Point(left, bottom + radius);
                Point(left, top - radius);
                Point(left + radius - diagonal, top - radius + diagonal);
                Point(left + radius, top);
            }
            else { Point(left, bottom); Point(left, top); }
            if (roundRight)
            {
                Point(right - radius, top);
                Point(right - radius + diagonal, top - radius + diagonal);
                Point(right, top - radius);
                Point(right, bottom + radius);
                Point(right - radius + diagonal, bottom + radius - diagonal);
                Point(right - radius, bottom);
            }
            else { Point(right, top); Point(right, bottom); }
            for (int i = first + 1; i + 1 < pos.Count; i++)
            {
                tris.Add(first); tris.Add(front ? i : i + 1); tris.Add(front ? i + 1 : i);
            }
        }

        /// <summary>Barrier element between x0 and x1: trapezoid cross-section in the y-z plane.</summary>
        static void Prism(List<Vector3> pos, List<Vector3> nrm, List<Vector2> uv, List<int> tris, float x0, float x1, float halfBase, float halfTop, float y0, float y1)
        {
            Vector3 a0 = new Vector3(x0, y0, -halfBase), b0 = new Vector3(x0, y1, -halfTop), c0 = new Vector3(x0, y1, halfTop), d0 = new Vector3(x0, y0, halfBase);
            Vector3 a1 = new Vector3(x1, y0, -halfBase), b1 = new Vector3(x1, y1, -halfTop), c1 = new Vector3(x1, y1, halfTop), d1 = new Vector3(x1, y0, halfBase);
            s_Inside = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f);
            Face(pos, nrm, uv, tris, a1, b1, b0, a0);   // front slope (towards −z)
            Face(pos, nrm, uv, tris, b1, c1, c0, b0);   // top
            Face(pos, nrm, uv, tris, d0, c0, c1, d1);   // back slope
            Face(pos, nrm, uv, tris, a0, b0, c0, d0);   // end x0
            Face(pos, nrm, uv, tris, d1, c1, b1, a1);   // end x1
        }

        /// <summary>Quad with its own vertices and a flat normal; the winding is flipped if it does not match the normal.</summary>
        static Vector3 s_Inside;

        static void Face(List<Vector3> pos, List<Vector3> nrm, List<Vector2> uv, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            // Unity front faces are clockwise: normal = (b − a) × (c − a) for a clockwise a-b-c seen from the front.
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(n, (a + b + c + d) * 0.25f - s_Inside) < 0f) { (b, d) = (d, b); n = -n; }
            int i = pos.Count;
            pos.Add(a); pos.Add(b); pos.Add(c); pos.Add(d);
            for (int k = 0; k < 4; k++) nrm.Add(n);
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(0f, 1f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(1f, 0f));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }
    }
}
