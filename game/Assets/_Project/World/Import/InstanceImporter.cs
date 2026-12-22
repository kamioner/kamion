using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.Build;
using UnityEditor;
using UnityEngine;
using static Game.World.Import.MiniJson;

namespace Game.World.Import
{
    /// <summary>
    /// Bakes the point instances of a region (instances_*.json) and their prototype libraries
    /// (art-source/world/props/street_props.glb, art-source/world/vegetation/trees.glb + trees_lod2.glb impostors) into a
    /// <see cref="WorldInstanceSet"/> drawn by <see cref="WorldInstances"/> (GPU instancing, ADR 0012).
    ///
    /// Frames (docs/WORLD_GENERATION.md): props are authored "x right, y front, z up" and written as glTF (−x, z, y), so
    /// in Unity (after the reader's x mirror) local = (x, z, y): +Z is the front. yaw turns the prototype's front onto the
    /// direction (−sin yaw, cos yaw) in (E, N) → Unity rotation Euler(0, −yaw°, 0); sz scales the vertical axis.
    /// Trees come from Blender (export_yup: glTF = (bx, bz, −by)), so Unity local = (−bx, bz, −by); the instance rotation
    /// is Blender's Euler XYZ (lean cos 3yaw, lean sin 3yaw, yaw) about (E, N, U) as in tools/blender/world/render_control.py,
    /// scale h / href_m, base sunk 0.15 m.
    /// </summary>
    public static class InstanceImporter
    {
        public const float CellM = 64f;

        /// <summary>
        /// Fab details have independent bounds/culling cells, so their new geometry cannot change a legacy
        /// forest cell's frustum, near/far LOD band or HLOD switch. Bit 50 is outside the region grid domain.
        /// Toggle rather than OR: negative boundary cells already have that bit set by signed grid encoding.
        /// Legacy keys, matrix storage and collider placement are unchanged.
        /// </summary>
        public static long DetailCellKey(long cellKey, bool fab) => fab ? cellKey ^ (1L << 50) : cellKey;

        /// <summary>
        /// Instance records with "tier": "high" (garden trees, ADR 0132 p. 17) get their own cells (bit 51, disjoint
        /// from the legacy and the Fab cells) and are stored after the legacy matrices, so a tier that skips them
        /// (Low) draws exactly the set it drew without them: same cell bounds, same runs, same thinning indices.
        /// </summary>
        public static long HighOnlyCellKey(long cellKey, bool highOnly) => highOnly ? cellKey ^ (1L << 51) : cellKey;

        /// <summary>True for the instance field "tier": "high"; a missing or any other value = every tier.</summary>
        public static bool IsHighOnly(object tier) => tier is string s && string.Equals(s, "high", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// ADR 0154: explicit garden_canopy_width opt-in, only for High-only trees.
        /// Scale both horizontal model axes equally; keep height, origin, lean and yaw.
        /// Missing/invalid data and every legacy/Low record retain the original matrix.
        /// </summary>
        public static Matrix4x4 ApplyGardenCanopyWidth(Matrix4x4 source, bool highOnly, float width)
        {
            if (!highOnly || float.IsNaN(width) || float.IsInfinity(width) || width < 1f || width > 1.5f || width == 1f)
                return source;
            return source * Matrix4x4.Scale(new Vector3(width, 1f, width));
        }


        /// <summary>
        /// ADR 0352 (critic s24 wave 11: "identical lollipop trees in the distance"): horizontal scale of a library
        /// tree, 0.84-1.0 of the modelled width, from a hash of its position (cm) - the same prototype at the same
        /// height no longer repeats one silhouette, on every LOD (cards, impostor, trunk collider share the matrix).
        /// Never wider than the model: the road clearance of ADR 0347 is measured on the unscaled mesh. WORKING_VALUE.
        /// </summary>
        public static float TreeCrownWidth(float e, float n)
        {
            unchecked
            {
                uint h = (uint)Mathf.RoundToInt(e * 100f) * 0x9E3779B1u ^ ((uint)Mathf.RoundToInt(n * 100f) * 0x85EBCA77u);
                h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
                return 0.84f + 0.16f * (h / 4294967295f);
            }
        }

        /// <summary>Scale both horizontal model axes by width (0.5..1); height, origin, lean and yaw are kept.</summary>
        public static Matrix4x4 ApplyTreeCrownWidth(Matrix4x4 source, float width)
        {
            if (float.IsNaN(width) || width < 0.5f || width >= 1f) return source;
            return source * Matrix4x4.Scale(new Vector3(width, 1f, width));
        }

        /// <summary>
        /// Keep every pre-Fab matrix at its legacy sorted index. Runtime forest thinning uses the absolute
        /// matrix index, so inserting licensed details into the old sort changes the selected trees. Sort the
        /// unchanged legacy input separately with precisely the old comparison (including its equal-key order),
        /// then append the separately sorted Fab matrices. Cell runs may point into either storage partition.
        /// This pure helper also permits an asset-free regression test without importing editor assemblies.
        /// </summary>
        public static int[] LegacyStorageOrder(long[] cells, bool[] forests, int[] prototypes, bool[] fab)
        {
            if (cells == null || forests == null || prototypes == null || fab == null)
                throw new ArgumentNullException("Instance sort keys");
            int count = cells.Length;
            if (forests.Length != count || prototypes.Length != count || fab.Length != count)
                throw new ArgumentException("Instance sort key lengths differ");
            var legacy = new List<int>();
            var details = new List<int>();
            for (int i = 0; i < count; i++) (fab[i] ? details : legacy).Add(i);
            int Compare(int a, int b) => cells[a] != cells[b] ? cells[a].CompareTo(cells[b])
                : forests[a] != forests[b] ? forests[a].CompareTo(forests[b]) : prototypes[a].CompareTo(prototypes[b]);
            legacy.Sort(Compare);
            details.Sort(Compare);
            legacy.AddRange(details);
            return legacy.ToArray();
        }

        public sealed class Colliders
        {
            public readonly List<(string proto, Matrix4x4 m, Bounds local)> Items = new List<(string, Matrix4x4, Bounds)>();
            public int Count => Items.Count;
            /// <summary>Automatic boom barriers (instances "barrier_boom" with a "barrier" object; DepotBarrier, MA-003).</summary>
            public readonly List<Barrier> Barriers = new List<Barrier>();
        }

        /// <summary>One boom of a depot gate: transform of the hinge (region-root space), boom mesh + materials, drive data.</summary>
        public sealed class Barrier
        {
            public Matrix4x4 M;
            public Mesh Mesh;
            public Material[] Materials;
            public float Length = 5.85f, OpenDeg = 85f, Travel = 1f;
        }

        static readonly Lazy<Dictionary<string, object>> LandmarkPolicies = new Lazy<Dictionary<string, object>>(
            () => Obj(Parse(File.ReadAllText(Path.Combine(EditorTools.RepoRoot, "art-source", "world", "landmarks", "lod_policy.json")))));

        static Dictionary<string, object> LandmarkPolicy(string proto) =>
            proto.StartsWith("landmark_", StringComparison.Ordinal)
                ? LandmarkPolicies.Value.FirstOrDefault(kv => proto.StartsWith(kv.Key, StringComparison.Ordinal)).Value as Dictionary<string, object>
                : null;

        /// <summary>LOD end distances (m at lodBias 1; last = cull) and shadow mask per prototype family. WORKING_VALUE.</summary>
        static (float[] ends, int shadowMask) Policy(string proto, int lodCount)
        {
            float[] e;
            var landmark = LandmarkPolicy(proto);
            // Trees: the forest along DK8 is the worst view - with 30/100 m it drew 0.78 M instanced triangles on
            // Medium (budget 0.55 M for everything); 20/60 m keeps Medium at ~0.3 M there.
            if (proto.StartsWith("tree_shrub")) e = new[] { 12f, 40f, 300f };
            // ADR 0187: forest floor plants (bilberry / fern mounds, High tier only, no impostor): gone beyond 90 m.
            else if (proto.StartsWith("tree_floor")) e = new[] { 25f, 90f };
            else if (proto.StartsWith("tree_")) e = new[] { 20f, 60f, 1000f };
            else if (proto.StartsWith("fab_")) e = new[] { 12f, 30f, 65f };
            else if (proto.StartsWith("lamp_")) e = new[] { 60f, 400f };
            else if (proto == "pylon" || proto == "power_pole") e = new[] { 80f, 1500f };
            // ADR 0127: lattice sign portals / cantilevers and their overhead boards are road landmarks 16-20 m wide:
            // with the generic sign policy they dropped to LOD1 at 25 m and were culled at 125 m on Low (lodBias 0.5).
            else if (proto.StartsWith("sign_gantry_") || proto.StartsWith("sign_cantilever_")) e = new[] { 100f, 800f };
            else if (proto.StartsWith("board_OB_")) e = new[] { 50f, 800f };
            else if (proto.StartsWith("plate_") || proto.StartsWith("board_") || proto.StartsWith("sign_") || proto.StartsWith("signal_")) e = new[] { 50f, 250f };
            else if (landmark != null) e = Arr(landmark.Get("ends_m")).Select(m => (float)Num(m)).ToArray();
            else if (proto.StartsWith("bus_shelter") || proto.EndsWith("_gate")) e = new[] { 60f, 300f };   // ADR 0162: BKM variants
            // Landmarks (chimneys): visible across the district, never culled inside the far plane.
            else if (proto.StartsWith("landmark_")) e = new[] { 650f, 20000f };
            // Vehicles (ADR 0041 v4, REVIEW r6 W-N6): LOD switches x lodBias, cull FIXED at VehicleCullM on every tier
            // (WorldInstances.IsVehicle), so Low shows the same parked cars and truck rigs as High.
            // Cars / vans: LOD0 detail, LOD1 simple wheels, LOD2 profile prism (~55 tris). Low (lodBias 0.5): 16 / 42.5 / 300 m
            // (LOD0 floor WorldInstances.VehicleLod0MinM, ADR 0041 r8; 12.5 m without it). LOD1 end 90 -> 85 m with the richer r8 LOD1: keeps the stretch_04 High
            // frame estimate under 2.0 M (build_world.mesh_budget).
            else if (proto.StartsWith("car_") || proto.StartsWith("van_")) e = new[] { 25f, 85f, WorldInstances.VehicleCullM };
            else if (proto.StartsWith("tractor_") || proto.StartsWith("trailer_")) e = new[] { 40f, WorldInstances.VehicleCullM };
            else if (proto.StartsWith("bale_")) e = new[] { 35f, 340f };   // ADR 0346: rural field bales (High: 52.5 / 510 m; Low: 17.5 / 170 m)
            else e = new[] { 30f, 120f };   // bench, bollard, waste bin, street cabinet, pallets, containers
            // Mirror: tools/worldgen/roads/build_world.py instance_ends() (frame estimate) - keep the two in sync.
            if (e.Length > lodCount) e = new[] { e[0] }.Concat(e.Skip(e.Length - lodCount + 1)).ToArray();
            // A hall shades the yard in front of it, a viaduct the road under it: LOD1 keeps casting (no pop at the LOD switch).
            int shadows = landmark != null ? (int)Num(landmark.Get("shadow_mask"))
                : proto.StartsWith("tree_") ? 0b011 : 0b001;
            return (e.Take(lodCount).ToArray(), shadows);
        }

        internal static Dictionary<string, GlbReader> ValidateLandmarks(
            string region, List<string> files, string libraryDir, Dictionary<string, object> requirements)
        {
            var needed = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string file in files)
                foreach (var row in ReadInstances(file))
                {
                    var item = Obj(row);
                    string name = Str(item.Get("p"));
                    if (name.StartsWith("landmark_", StringComparison.Ordinal) &&
                        !name.StartsWith("landmark_chimney_", StringComparison.Ordinal))
                        needed.TryAdd(name, $"{Path.GetFileName(file)}, {Str(item.Get("src"))}");
                }

            if (requirements != null)
                foreach (var entry in requirements)
                    if (!needed.ContainsKey(entry.Key))
                        throw new InvalidDataException($"[IMPORT] {region}: no instance row for required landmark '{entry.Key}'");

            var resolved = new Dictionary<string, GlbReader>(StringComparer.Ordinal);
            if (needed.Count == 0) return resolved;
            var candidates = needed.Keys.ToDictionary(name => name, _ => new List<string>(), StringComparer.Ordinal);
            var unreadable = new List<string>();
            if (Directory.Exists(libraryDir))
                foreach (string file in Directory.EnumerateFiles(libraryDir, "*.glb", SearchOption.AllDirectories)
                             .OrderBy(x => x, StringComparer.Ordinal))
                {
                    string[] names;
                    try { names = GlbReader.MeshNodeNames(file).ToArray(); }
                    catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is ArgumentException ||
                                               ex is FormatException || ex is InvalidCastException ||
                                               ex is NullReferenceException || ex is InvalidOperationException || ex is IndexOutOfRangeException)
                    {
                        unreadable.Add(file);
                        continue;
                    }
                    foreach (string name in names)
                        if (candidates.TryGetValue(name, out var matches)) matches.Add(file);
                }

            var libraries = new Dictionary<string, GlbReader>(StringComparer.Ordinal);
            var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in needed)
            {
                string name = pair.Key;
                var matches = candidates[name];
                var requirement = requirements?.Get(name) as Dictionary<string, object>;
                string expectedFile = requirement == null ? null : Path.Combine(libraryDir, Str(requirement.Get("file")));
                InvalidDataException Error(string reason, Exception inner = null) =>
                    new InvalidDataException($"[IMPORT] {region}, {pair.Value}: landmark '{name}' {reason}", inner);
                if (matches.Count == 0)
                    throw Error($"missing. Restore {expectedFile ?? libraryDir}. Unreadable GLBs: {string.Join(", ", unreadable)}");
                if (matches.Count != 1)
                    throw Error($"has duplicate mesh nodes: {string.Join(", ", matches)}");
                string path = matches[0];
                if (expectedFile != null && !string.Equals(Path.GetFullPath(expectedFile), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
                    throw Error($"found in {path}, expected {expectedFile}");
                if (requirement != null)
                {
                    if (!hashes.TryGetValue(path, out string hash))
                    {
                        hashes[path] = hash = RegionImporter.Sha256(path);
                    }
                    if (hash != Str(requirement.Get("sha256")))
                        throw Error($"SHA-256 mismatch. Restore {path}");
                }

                if (!libraries.TryGetValue(path, out var lib))
                {
                    try { libraries[path] = lib = GlbReader.Load(path); }
                    catch (Exception ex) when (!(ex is OutOfMemoryException))
                    {
                        throw Error($"cannot be loaded. Restore {path}", ex);
                    }
                }
                var policy = LandmarkPolicy(name);
                int lodCount = requirement != null ? (int)Num(requirement.Get("lod_count"))
                    : policy != null ? Arr(policy.Get("ends_m")).Count
                    : lib.Find(name + ".lod2") != null ? 3 : lib.Find(name + ".lod1") != null ? 2 : 1;
                if (lodCount < 1 || lodCount > 3) throw Error($"invalid LOD count {lodCount} for {path}");
                for (int lod = 0; lod < 3; lod++)
                {
                    string nodeName = lod == 0 ? name : name + ".lod" + lod;
                    var nodes = lib.Nodes.Where(node => node.Name == nodeName).ToArray();
                    if (lod < lodCount ? nodes.Length != 1 || !nodes[0].Primitives.Any(p => p.Indices.Length >= 3)
                                       : nodes.Length != 0)
                        throw Error($"unexpected or incomplete LOD node '{nodeName}'. Restore {path}");
                }
                resolved.Add(name, lib);
            }
            return resolved;
        }

        // sign_post.col is a unit post. The instance matrix already scales it to the full
        // physical height (sz). Extending it first can pierce a viaduct above the sign.
        static float ColliderTop(string prototype, float meshTop, float footHeight) =>
            prototype == "sign_post" ? meshTop : footHeight;

        static bool InsideDrivingLane(Vector2[] route, Vector2 point)
        {
            for (int i = 1; i < route.Length; i++)
            {
                Vector2 offset = point - route[i - 1], segment = route[i] - route[i - 1];
                float t = segment.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(offset, segment) / segment.sqrMagnitude) : 0f;
                if ((offset - t * segment).sqrMagnitude <= StartClearance.HalfWidthM * StartClearance.HalfWidthM)
                    return true;
            }
            return false;
        }

        static List<object> ReadInstances(string file)
        {
            if (!File.Exists(file)) throw new FileNotFoundException(file + " missing - rerun build_world.py");
            return Arr(Obj(Parse(File.ReadAllText(file))).Get("instances"));
        }

        // Immutable across regions. A changed library or ground extension gets a new asset.
        internal static Mesh SharedPrototype(string regionDir, Mesh baked)
        {
            string root = regionDir.Substring(0, regionDir.LastIndexOf('/'));
            string folder = root + "/_Shared/Prototypes";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                if (!AssetDatabase.IsValidFolder(root + "/_Shared"))
                    AssetDatabase.CreateFolder(root, "_Shared");
                AssetDatabase.CreateFolder(root + "/_Shared", "Prototypes");
            }
            string path = $"{folder}/{RegionImporter.MeshKey(baked)}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(baked);
                return existing;
            }
            if (File.Exists(Path.Combine(EditorTools.ProjectRoot, path)))
                throw new InvalidDataException($"Unreadable shared prototype: {path}");
            AssetDatabase.CreateAsset(baked, path);
            if (!AssetDatabase.Contains(baked)) throw new IOException($"Cannot create {path}");
            return baked;
        }

        public static WorldInstanceSet Build(RegionImporter.Result r, List<string> instanceFiles, out Colliders colliders)
        {
            string art = Path.Combine(EditorTools.RepoRoot, "art-source", "world");
            var landmarkLibs = r.LandmarkLibraries ??
                ValidateLandmarks(r.Region, instanceFiles, Path.Combine(art, "landmarks"), null);
            var props = GlbReader.Load(WorldLibrary.Resolve(r.Region, "props", "street_props.glb"));   // ADR 0174: per-region library
            Debug.Log($"[IMPORT] street library: {(WorldLibrary.HasRegionProps(r.Region) ? "region " + r.Region : "shared art-source")} ({WorldLibrary.Resolve(r.Region, "props", "street_props.glb")})");
            var trees = GlbReader.Load(Path.Combine(art, "vegetation", "trees.glb"));
            var impostors = GlbReader.Load(Path.Combine(art, "vegetation", "trees_lod2.glb"));
            var treeMeta = Obj(Obj(Parse(File.ReadAllText(Path.Combine(art, "vegetation", "trees_meta.json")))).Get("trees"));

            string path = $"{r.Dir}/Instances.asset";
            AssetDatabase.DeleteAsset(path);
            var set = ScriptableObject.CreateInstance<WorldInstanceSet>();
            set.name = "Instances_" + r.Region;
            AssetDatabase.CreateAsset(set, path);
            Directory.CreateDirectory(Path.Combine(EditorTools.ProjectRoot, r.Dir, "Materials", "Proto"));

            var protoIndex = new Dictionary<string, int>();
            var protos = new List<WorldInstanceSet.Prototype>();
            var materials = new List<Material>();
            var noShadow = new List<int>();
            var colMeshes = new Dictionary<string, Bounds?>();
            var contactOf = new Dictionary<int, int>();   // vehicle prototype -> its contact patch prototype (ADR 0050)
            long bytes = 0;

            int Proto(string name, int baseBand = 0)
            {
                string key = baseBand == 0 ? name : $"{name}.base{baseBand}";
                if (protoIndex.TryGetValue(key, out int idx)) return idx;
                float baseDepth = baseBand == 0 ? 0f : Mathf.Pow(2f, baseBand - 1) * 0.125f;
                bool tree = name.StartsWith("tree_");
                var lodNodes = new List<(GlbReader g, GlbReader.MeshNode n)>();
                var src = landmarkLibs.TryGetValue(name, out var landmark) ? landmark : tree ? trees : props;
                var n0 = src.Find(name);
                if (n0 == null && name.StartsWith("fab_") && FabMaterials.Library(name) is string fabPath)
                {
                    src = GlbReader.Load(fabPath);
                    n0 = src.Find(name);
                }
                if (n0 == null) { Debug.LogWarning($"[IMPORT] prototype '{name}' not in the library - instances skipped"); protoIndex[key] = -1; return -1; }
                lodNodes.Add((src, n0));
                var n1 = src.Find(name + ".lod1");
                if (n1 != null) lodNodes.Add((src, n1));
                if (tree && impostors.Find(name + ".lod2") is GlbReader.MeshNode n2) lodNodes.Add((impostors, n2));
                else if (!tree && n1 != null && src.Find(name + ".lod2") is GlbReader.MeshNode p2) lodNodes.Add((src, p2));
                var p = new WorldInstanceSet.Prototype { name = name, groundBaseDepth = baseDepth };
                if (baseDepth > 0f)
                {
                    p.unextendedBaseY = n0.Primitives.SelectMany(prim => prim.Positions).Select(v => v.y).DefaultIfEmpty().Min();
                    p.hasUnextendedBaseY = true;
                }
                var lods = new List<Mesh>();
                var starts = new List<int>();
                foreach (var (g, n) in lodNodes)
                {
                    // ADR0153: a data-flagged yard LOD2 can reuse its LOD1 mesh/material slots.
                    // No duplicate native mesh or material allocation for the identical silhouette.
                    if (n0.Extras != null && n0.Extras.Get("vehicle_lod_atlas") is bool atlas && atlas
                        && n.Extras != null && n.Extras.Get("vehicle_lod_alias") != null)
                    {
                        int alias = (int)Num(n.Extras.Get("vehicle_lod_alias"));
                        if (alias < 0 || alias >= lods.Count) throw new InvalidOperationException("Invalid vehicle LOD alias: " + name);
                        lods.Add(lods[alias]); starts.Add(starts[alias]); continue;
                    }
                    starts.Add(materials.Count);
                    bool uv = false, uv1 = false;
                    foreach (var prim in n.Primitives)
                    {
                        var mat = ProtoMaterial(r, g, prim.Material, out bool textured);
                        // ADR 0123: manifest "cast_shadows": false (alpha-tested railing bars of the hero viaduct). The
                        // URP material validation turns the ShadowCaster pass of an opaque Lit material back on, so
                        // the flag lives with the instance set and WorldInstances draws the submesh without shadows.
                        if (prim.Material != null && r.MaterialDefs.TryGetValue(prim.Material, out var mdef) && mdef.Get("cast_shadows") is bool castSh && !castSh)
                            noShadow.Add(materials.Count);
                        materials.Add(mat);
                        uv |= textured;
                        if (prim.Material == "car_plate" && prim.Uv1 != null) uv1 = true;
                        // ADR 0071 r11: wall-top / sill run-off space of the hero hall (TEXCOORD_1, only where the
                        // material reads it and the primitive carries it)
                        if (prim.Uv1 != null && prim.Material != null && r.MaterialDefs.TryGetValue(prim.Material, out var pd))
                        {
                            WorldPbrMaterials.Channels(pd, prim.Material, out _, out bool pu1, out _);
                            uv1 |= pu1;
                        }
                    }
                    bool impostor = tree && ReferenceEquals(g, impostors);
                    var prims = baseDepth > 0f ? ExtendTreeBase(n, baseDepth) : n.Primitives;
                    string meshName = baseBand == 0 ? n.Name : $"{n.Name}.base{baseBand}";
                    var mesh = WorldMeshBake.Compact(meshName, prims, new WorldMeshBake.Options { Uv0 = uv, Uv1 = uv1 });
                    // ADR 0136: tree impostor quad -> tight band polygon around the views' alpha (~1/3 of the fragments).
                    if (impostor) ImpostorTrimBake.Apply(mesh, n, materials[starts[starts.Count - 1]], baseDepth);
                    mesh = SharedPrototype(r.Dir, mesh);
                    bytes += WorldMeshBake.GpuBytes(mesh);
                    lods.Add(mesh);
                }
                p.lods = lods.ToArray();
                p.materialStart = starts.ToArray();
                var (ends, mask) = Policy(name, p.lods.Length);
                // ADR0153: explicit opt-in data leaves all existing policy branches unchanged.
                if (n0.Extras != null && n0.Extras.Get("vehicle_lod_atlas") is bool atlasPolicy && atlasPolicy)
                    ends = VehicleLodAtlasMaterials.LodEnds(n0.Extras, p.lods.Length);
                p.lodEndM = ends;
                p.shadowLodMask = mask;
                // Prop collider = box around the part of the .col mesh below 2.6 m (the post / foot), extended to 2.6 m.
                // The whole .col bounds of a lamp or signal mast include the arm over the carriageway: a box around it
                // was a wall across the lane (route test stuck at s = 613 m, S24+ autopilot stopped). Gates (lift,
                // sliding) get none for now: they are open in gameplay and their boom crosses the access road.
                var col = !tree && !name.EndsWith("_gate") ? props.Find(name + ".col") : null;
                if (col != null)
                {
                    const float h = 2.6f;
                    Bounds? b = null;
                    foreach (var prim in col.Primitives)
                        foreach (var v in prim.Positions)
                            if (v.y <= h) { if (b == null) b = new Bounds(v, Vector3.zero); else { var bb = b.Value; bb.Encapsulate(v); b = bb; } }
                    if (b != null)
                    {
                        var bv = b.Value;
                        bv.SetMinMax(bv.min, new Vector3(bv.max.x, ColliderTop(name, bv.max.y, h), bv.max.z));
                        colMeshes[name] = bv;
                    }
                }
                idx = protos.Count;
                protos.Add(p);
                protoIndex[key] = idx;
                // Contact shadow / AO patch of a vehicle (ADR 0050): node "<name>.contact"; every vehicle instance also
                // becomes an instance of the patch prototype of its spec (one instanced draw per spec for all vehicles).
                if (!tree && props.Find(name + ".contact") is GlbReader.MeshNode cn)
                    contactOf[idx] = ContactProto(cn, name);
                return idx;
            }

            // One prototype per distinct contact spec: a single LOD (the patch quad) culled with the vehicles, no shadows.
            int ContactProto(GlbReader.MeshNode cn, string vehicle)
            {
                var spec = cn.Extras != null ? cn.Extras.Get("contact") as Dictionary<string, object> : null;
                var mat = ContactMaterial(r, spec, vehicle, out string id);
                // ADR 0071 r11: static yard props (containers, gatehouse, barrier cabinets) also carry a contact spec.
                // Their patch is culled with THEM (policy ends x lodBias), not at the fixed vehicle distance: the name
                // must not start with "contact_" (WorldInstances.IsVehicle = fixed cull) or the patch would outlive its
                // prop on Low.
                bool vehicleOwner = WorldInstances.IsVehicle(vehicle);
                if (!vehicleOwner) id = "prop" + id;
                float cullM = vehicleOwner ? WorldInstances.VehicleCullM : Policy(vehicle, 3).Item1.Last();
                if (protoIndex.TryGetValue(id, out int ci)) return ci;
                var mesh = WorldMeshBake.Compact(id, cn.Primitives, new WorldMeshBake.Options());
                mesh = SharedPrototype(r.Dir, mesh);
                bytes += WorldMeshBake.GpuBytes(mesh);
                var cp = new WorldInstanceSet.Prototype
                {
                    name = id, lods = new[] { mesh }, materialStart = new[] { materials.Count },
                    lodEndM = new[] { cullM }, shadowLodMask = 0,
                };
                materials.Add(mat);
                ci = protos.Count;
                protos.Add(cp);
                protoIndex[id] = ci;
                return ci;
            }

            // ---- instances ----
            var items = new List<(long cell, bool forest, int proto, Matrix4x4 m, bool highOnly, Color32 wear)>();
            colliders = new Colliders();
            var corridor = r.Chunks.Where(c => c.Corridor).ToList();
            float minE = r.Chunks.Min(c => c.Min.x), minN = r.Chunks.Min(c => c.Min.y);
            long CellKey(float e, float n) => ((long)Mathf.Floor((n - minN) / CellM) << 20) | (long)Mathf.Floor((e - minE) / CellM);

            // ---- forest HLOD cells (ADR 0015): one mesh per 64 m cell; its trees ("fc") go into that instance cell ----
            var hlods = new List<WorldInstanceSet.Hlod>();
            var hlodKey = new Dictionary<string, long>();
            var hlodOfKey = new Dictionary<long, int>();
            var hlodChunk = new List<string>();
            var hlodSrc = new List<int>();
            int srcIndex = -1;
            foreach (var (cid, node, chunkId) in r.ForestHlod)
            {
                srcIndex++;
                if (hlodKey.ContainsKey(cid)) { Debug.LogWarning($"[IMPORT] forest HLOD cell {cid} appears twice"); continue; }
                var h = new WorldInstanceSet.Hlod { id = cid, materialStart = materials.Count };
                if (node.Extras != null && node.Extras.Get("trees") != null) h.trees = (int)Num(node.Extras.Get("trees"));
                foreach (var prim in node.Primitives)
                {
                    Material hm = null;
                    if (prim.Material == null || !r.Materials.TryGetValue(prim.Material, out hm))
                        Debug.LogWarning($"[IMPORT] forest HLOD {cid}: material '{prim.Material}' not in manifest");
                    materials.Add(hm);
                }
                h.mesh = WorldMeshBake.Compact("forest_hlod_" + cid, node.Primitives, new WorldMeshBake.Options { Uv0 = true });
                AssetDatabase.AddObjectToAsset(h.mesh, set);
                bytes += WorldMeshBake.GpuBytes(h.mesh);
                var c = h.mesh.bounds.center;
                long key = CellKey(c.x, c.z);
                if (hlodOfKey.ContainsKey(key)) { Debug.LogWarning($"[IMPORT] forest HLOD {cid}: instance cell already has an HLOD"); continue; }
                hlodKey[cid] = key;
                hlodOfKey[key] = hlods.Count;
                hlods.Add(h);
                hlodChunk.Add(chunkId);
                hlodSrc.Add(srcIndex);
            }
            // Per-chunk merge of the HLOD cells (one submesh per material): drawn instead of the cells when the whole
            // chunk is beyond the switch distance - a cell draw per material cost 550 draws in the truck-34 view on High.
            var groups = new List<WorldInstanceSet.HlodGroup>();
            foreach (var g in Enumerable.Range(0, hlods.Count).GroupBy(i => hlodChunk[i]))
            {
                var byMat = new Dictionary<string, List<GlbReader.Primitive>>();
                foreach (int hi in g)
                {
                    hlods[hi].group = groups.Count;
                    foreach (var prim in r.ForestHlod[hlodSrc[hi]].node.Primitives)
                    {
                        string mk = prim.Material ?? "";
                        if (!byMat.TryGetValue(mk, out var list)) byMat[mk] = list = new List<GlbReader.Primitive>();
                        list.Add(prim);
                    }
                }
                var grp = new WorldInstanceSet.HlodGroup { id = g.Key, materialStart = materials.Count };
                var merged = new List<GlbReader.Primitive>();
                foreach (var kv in byMat.OrderBy(k => k.Key, StringComparer.Ordinal))
                {
                    merged.Add(MergePrimitives(kv.Value));
                    r.Materials.TryGetValue(kv.Key, out var gm);
                    materials.Add(gm);
                }
                grp.mesh = WorldMeshBake.Compact("forest_hlod_chunk_" + g.Key, merged, new WorldMeshBake.Options { Uv0 = true });
                AssetDatabase.AddObjectToAsset(grp.mesh, set);
                bytes += WorldMeshBake.GpuBytes(grp.mesh);
                groups.Add(grp);
            }
            int forestTrees = 0, forestOrphans = 0;
            foreach (var f in instanceFiles)
            {
                foreach (var io in ReadInstances(f))
                {
                    var it = Obj(io);
                    string p = Str(it.Get("p"));
                    float e = (float)Num(it.Get("e")), n = (float)Num(it.Get("n")), z = (float)Num(it.Get("z")), yaw = (float)Num(it.Get("yaw"));
                    // A splitter island inferred from the approach can overlap the through lane.
                    // Reject the whole synthetic assembly before creating either meshes or colliders.
                    if ((p == "sign_post" || p == "plate_C-9") &&
                        it.Get("src") is string source && source.StartsWith("rule:roundabout_island:", StringComparison.Ordinal) &&
                        InsideDrivingLane(r.RouteEN, new Vector2(e, n)))
                    {
                        Debug.LogWarning($"[IMPORT] {r.Region}: skipped {p} from {source} in driving lane at ({e}, {n})");
                        continue;
                    }
                    long cellKey = CellKey(e, n);
                    bool forest = false;
                    if (it.Get("fc") is string fc)
                    {
                        if (hlodKey.TryGetValue(fc, out long hk)) { cellKey = hk; forest = true; forestTrees++; }
                        else forestOrphans++;
                    }
                    Matrix4x4 m;
                    int baseBand = 0;
                    if (p.StartsWith("tree_"))
                    {
                        p = $"{p}_{(int)Num(it.Get("v"))}";
                        float href = treeMeta.Get(p) is Dictionary<string, object> tm ? (float)Num(tm.Get("href_m")) : 0f;
                        if (href <= 0f) { Debug.LogWarning($"[IMPORT] {p}: no href_m in trees_meta.json"); continue; }
                        float lean = it.Get("lean") != null ? (float)Num(it.Get("lean")) : 0f;
                        m = TreeMatrix(new Vector3(e, z - 0.15f, n), yaw, lean * Mathf.Cos(yaw * 3f), lean * Mathf.Sin(yaw * 3f), (float)Num(it.Get("h")) / href);
                        if (it.Get("garden_canopy_width") != null)
                            m = ApplyGardenCanopyWidth(m, IsHighOnly(it.Get("tier")), (float)Num(it.Get("garden_canopy_width")));
                        else
                            m = ApplyTreeCrownWidth(m, TreeCrownWidth(e, n));
                        if (it.Get("ground_base_extend_m") is object extension && m.m11 > 0f)
                        {
                            // Round up in model space so a few instances can share an extended mesh.
                            float depth = (float)Num(extension) / m.m11;
                            if (depth > 0f)
                                baseBand = 1 + Mathf.CeilToInt(Mathf.Log(Mathf.Max(1f, depth / 0.125f), 2f));
                        }
                    }
                    else
                    {
                        float sz = it.Get("sz") != null ? (float)Num(it.Get("sz")) : 1f;
                        var yawQ = Quaternion.Euler(0f, -yaw * Mathf.Rad2Deg, 0f);
                        var pos = new Vector3(e, z, n);
                        if (it.Get("tilt") is List<object> tiltList && tiltList.Count >= 2)
                        {
                            float txDeg = (float)Num(tiltList[0]);
                            float tyDeg = (float)Num(tiltList[1]);
                            float pivotDy = it.Get("pivot_dy") != null ? (float)Num(it.Get("pivot_dy")) : 0f;
                            var tiltQ = Quaternion.Euler(tyDeg, 0f, -txDeg);
                            var basePos = new Vector3(e, z - pivotDy, n);
                            m = Matrix4x4.TRS(basePos, tiltQ, Vector3.one) * Matrix4x4.TRS(new Vector3(0f, pivotDy, 0f), yawQ, new Vector3(1f, sz, 1f));
                        }
                        else
                        {
                            m = Matrix4x4.TRS(pos, yawQ, new Vector3(1f, sz, 1f));
                        }
                    }
                    int pi = Proto(p, baseBand);
                    if (pi < 0) continue;
                    // Boom of an automatic barrier: a GameObject with DepotBarrier (WorldSceneBuilder), not a static instance.
                    if (it.Get("barrier") is Dictionary<string, object> bd)
                    {
                        var bp = protos[pi];
                        var bar = new Barrier { M = m, Mesh = bp.lods[0], Materials = materials.Skip(bp.materialStart[0]).Take(bp.lods[0].subMeshCount).ToArray() };
                        if (bd.Get("L") != null) bar.Length = (float)Num(bd.Get("L"));
                        if (bd.Get("open_deg") != null) bar.OpenDeg = (float)Num(bd.Get("open_deg"));
                        if (bd.Get("travel") != null) bar.Travel = (float)Num(bd.Get("travel"));
                        colliders.Barriers.Add(bar);
                        continue;
                    }
                    Color32 wearCol = default;
                    if (it.Get("wear") is List<object> wearList && wearList.Count >= 4)
                    {
                        byte B(object v) => (byte)Mathf.Clamp(Mathf.RoundToInt((float)Num(v) * 255f), 0, 255);
                        wearCol = new Color32(B(wearList[0]), B(wearList[1]), B(wearList[2]), B(wearList[3]));
                    }
                    bool highOnly = IsHighOnly(it.Get("tier"));
                    long drawCellKey = HighOnlyCellKey(DetailCellKey(cellKey, p.StartsWith("fab_", StringComparison.Ordinal)), highOnly);
                    items.Add((drawCellKey, forest && !highOnly, pi, m, highOnly, wearCol));
                    if (contactOf.TryGetValue(pi, out int cpi)) items.Add((cellKey, false, cpi, m, false, default));
                    // no collider for a high-only instance: collision must not depend on the tier (ADR 0132 p. 17)
                    if (!highOnly && colMeshes.TryGetValue(p, out var cb) && cb.HasValue && corridor.Any(c => e >= c.Min.x && e < c.Max.x && n >= c.Min.y && n < c.Max.y))
                        colliders.Items.Add((p, m, cb.Value));
                }
            }

            var storageOrder = LegacyStorageOrder(items.Select(it => it.cell).ToArray(), items.Select(it => it.forest).ToArray(),
                items.Select(it => it.proto).ToArray(), items.Select(it => it.highOnly || protos[it.proto].name.StartsWith("fab_", StringComparison.Ordinal)).ToArray());
            var stored = storageOrder.Select(i => items[i]).ToArray();
            var mats = stored.Select(it => it.m).ToArray();
            bool anyWear = false;
            for (int i = 0; i < stored.Length; i++)
            {
                var w = stored[i].wear;
                if ((w.r | w.g | w.b | w.a) != 0) { anyWear = true; break; }
            }
            set.instanceWear = anyWear ? stored.Select(it => it.wear).ToArray() : Array.Empty<Color32>();
            // Each partition is already sorted. Record its contiguous runs before merging the run order;
            // sorting individual matrices again would reintroduce the unstable equal-key permutation.
            var orderedRuns = new List<(long cell, bool forest, int proto, int start, int count, bool highOnly)>();
            for (int i = 0; i < stored.Length;)
            {
                int start = i;
                var first = stored[i++];
                while (i < stored.Length && stored[i].cell == first.cell && stored[i].forest == first.forest && stored[i].proto == first.proto) i++;
                orderedRuns.Add((first.cell, first.forest, first.proto, start, i - start, first.highOnly));
            }
            orderedRuns.Sort((a, b) => a.cell != b.cell ? a.cell.CompareTo(b.cell) : a.forest != b.forest ? a.forest.CompareTo(b.forest) : a.proto.CompareTo(b.proto));
            var cells = new List<WorldInstanceSet.Cell>();
            var runs = new List<WorldInstanceSet.Run>();
            var hlodUsed = new bool[hlods.Count];
            for (int ri = 0; ri < orderedRuns.Count;)
            {
                long cell = orderedRuns[ri].cell;
                var c = new WorldInstanceSet.Cell { runStart = runs.Count };
                bool first = true;
                while (ri < orderedRuns.Count && orderedRuns[ri].cell == cell)
                {
                    var run = orderedRuns[ri++];
                    int pr = run.proto;
                    for (int i = run.start; i < run.start + run.count; i++)
                    {
                        var wb = Transform(protos[pr].lods[0].bounds, mats[i]);
                        if (first) { c.bounds = wb; first = false; } else c.bounds.Encapsulate(wb);
                    }
                    runs.Add(new WorldInstanceSet.Run { prototype = pr, start = run.start, count = run.count, forest = run.forest, highOnly = run.highOnly });
                    protos[pr].count += run.count;
                }
                c.runCount = runs.Count - c.runStart;
                if (hlodOfKey.TryGetValue(cell, out int hi))
                {
                    c.hlod = hi + 1;
                    c.bounds.Encapsulate(hlods[hi].mesh.bounds);
                    hlodUsed[hi] = true;
                }
                cells.Add(c);
            }
            for (int hi = 0; hi < hlods.Count; hi++)   // an HLOD cell without instances (cannot happen with MIN_TREES ≥ 8; kept for safety)
                if (!hlodUsed[hi]) cells.Add(new WorldInstanceSet.Cell { bounds = hlods[hi].mesh.bounds, runStart = runs.Count, runCount = 0, hlod = hi + 1 });
            set.prototypes = protos.ToArray();
            set.materials = materials.ToArray();
            set.noShadowMaterials = noShadow.ToArray();
            set.cells = cells.ToArray();
            set.runs = runs.ToArray();
            // compact TRS in the asset (26 B instead of 64 B per instance, ADR 0025); full matrices only when a matrix does not round-trip
            if (!set.Pack(mats)) Debug.LogWarning("[IMPORT] instances: a matrix does not round-trip as compact TRS, full matrices kept");
            set.hlods = hlods.ToArray();
            set.hlodGroups = groups.ToArray();
            Debug.Log($"[IMPORT] forest HLOD: {hlods.Count} cells, {hlods.Sum(h => Enumerable.Range(0, h.mesh.subMeshCount).Sum(k => (long)h.mesh.GetIndexCount(k) / 3))} triangles, " +
                      $"{forestTrees} forest trees switchable, {forestOrphans} with an unknown fc cell");
            EditorUtility.SetDirty(set);
            bytes += mats.Length * 64L;
            r.MemoryBytes["instances"] = bytes;
            Debug.Log($"[IMPORT] instances: {mats.Length} in {cells.Count} cells, {protos.Count} prototypes " +
                      $"({string.Join(", ", protos.OrderByDescending(q => q.count).Take(8).Select(q => $"{q.name} {q.count}"))}…), " +
                      $"{colliders.Count} prop colliders in the corridor, prototype meshes + matrices {bytes / 1048576.0:F1} MB");
            return set;
        }

        static GlbReader.Primitive MergePrimitives(List<GlbReader.Primitive> prims)
        {
            if (prims.Count == 1) return prims[0];
            var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var uv = new List<Vector2>(); var idx = new List<int>();
            foreach (var p in prims)
            {
                int b = pos.Count;
                pos.AddRange(p.Positions);
                if (p.Normals != null) nrm.AddRange(p.Normals); else nrm.AddRange(Enumerable.Repeat(Vector3.up, p.Positions.Length));
                if (p.Uv0 != null) uv.AddRange(p.Uv0); else uv.AddRange(new Vector2[p.Positions.Length]);
                foreach (int i in p.Indices) idx.Add(i + b);
            }
            return new GlbReader.Primitive { Material = prims[0].Material, Positions = pos.ToArray(), Normals = nrm.ToArray(), Uv0 = uv.ToArray(), Indices = idx.ToArray() };
        }

        static List<GlbReader.Primitive> ExtendTreeBase(GlbReader.MeshNode node, float depth)
        {
            // Trees and shrubs have a bark base. Forest-floor prototypes have leaf cards down to ground level.
            bool hasBark = node.Primitives.Any(p => p.Material != null && p.Material.StartsWith("bark_"));
            var prims = new List<GlbReader.Primitive>(node.Primitives.Count);
            foreach (var p in node.Primitives)
            {
                if (hasBark && (p.Material == null || !p.Material.StartsWith("bark_")))
                {
                    prims.Add(p);
                    continue;
                }
                var positions = (Vector3[])p.Positions.Clone();
                for (int i = 0; i < positions.Length; i++)
                    if (positions[i].y <= 0f) positions[i].y -= depth;
                prims.Add(new GlbReader.Primitive { Material = p.Material, Positions = positions,
                    Normals = p.Normals, Uv0 = p.Uv0, Uv1 = p.Uv1, Indices = p.Indices, Colors = p.Colors });
            }
            return prims;
        }

        /// <summary>Blender Euler XYZ (rx, ry, yaw) about (E, N, U), tree local from the export_yup GLB, uniform scale.</summary>
        static Matrix4x4 TreeMatrix(Vector3 pos, float yaw, float rx, float ry, float scale)
        {
            Matrix4x4 Rz(float a) { var m = Matrix4x4.identity; float c = Mathf.Cos(a), s = Mathf.Sin(a); m.m00 = c; m.m01 = -s; m.m10 = s; m.m11 = c; return m; }
            Matrix4x4 Ry(float a) { var m = Matrix4x4.identity; float c = Mathf.Cos(a), s = Mathf.Sin(a); m.m00 = c; m.m02 = s; m.m20 = -s; m.m22 = c; return m; }
            Matrix4x4 Rx(float a) { var m = Matrix4x4.identity; float c = Mathf.Cos(a), s = Mathf.Sin(a); m.m11 = c; m.m12 = -s; m.m21 = s; m.m22 = c; return m; }
            var rb = Rz(yaw) * Ry(ry) * Rx(rx);
            // P: Blender (x, y, z) → Unity (x, z, y). B: Unity tree local (ux, uy, uz) → Blender local (−ux, −uz, uy).
            var P = Matrix4x4.zero; P.m00 = 1; P.m12 = 1; P.m21 = 1; P.m33 = 1;
            var B = Matrix4x4.zero; B.m00 = -1; B.m12 = -1; B.m21 = 1; B.m33 = 1;
            var m3 = P * rb * B * Matrix4x4.Scale(Vector3.one * scale);
            m3.m03 = pos.x; m3.m13 = pos.y; m3.m23 = pos.z;
            return m3;
        }

        static Bounds Transform(Bounds b, Matrix4x4 m)
        {
            var c = m.MultiplyPoint3x4(b.center);
            var e = b.extents;
            var ext = new Vector3(
                Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z,
                Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z,
                Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z);
            return new Bounds(c, ext * 2f);
        }

        // ------------------------------------------------------------------------------------------------- materials
        static readonly Dictionary<string, Material> s_ProtoMats = new Dictionary<string, Material>();

        /// <summary>
        /// Kamion/World Vehicle Contact material for a prototype's contact spec (ADR 0050). Prototypes with the same spec
        /// (one body in six colours) share one asset, named after a hash of the spec so a reimport overwrites it in place.
        /// </summary>
        static Material ContactMaterial(RegionImporter.Result r, Dictionary<string, object> spec, string proto, out string id)
        {
            if (spec == null) Debug.LogWarning($"[IMPORT] {proto}: vehicle_contact patch without a contact spec - shader defaults");
            var key = new System.Text.StringBuilder();
            if (spec != null)
                foreach (var k in spec.Keys.OrderBy(k => k, StringComparer.Ordinal))
                {
                    key.Append(k).Append('=');
                    foreach (var x in Arr(spec[k])) key.Append(((float)Num(x)).ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(',');
                    key.Append(';');
                }
            string hash;
            using (var sha = System.Security.Cryptography.SHA256.Create())
                hash = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(key.ToString()))).Replace("-", "").ToLowerInvariant();
            id = "contact_" + hash.Substring(0, 10);
            if (s_ProtoMats.TryGetValue(id, out var cached) && cached != null) return cached;
            var mat = RegionImporter.VehicleContactMaterial($"{r.Dir}/Materials/Proto/M_{id}.mat", spec);
            s_ProtoMats[id] = mat;
            return mat;
        }

        /// <summary>
        /// Material of a prototype primitive: region materials (manifest) for plain parts; URP Lit with the library's own
        /// textures (art-source PNG, imported with mobile settings) for sign faces, bark, leaves and impostors.
        /// Leaves / impostors: alpha clip 0.5 with coverage-preserving mips and alpha-to-coverage under MSAA, double sided
        /// (glTF BLEND would need sorting per instance). Sign faces: alpha clip, back faces culled (the plate back hides
        /// them from behind, as in the Blender renders).
        /// </summary>
        static Material ProtoMaterial(RegionImporter.Result r, GlbReader g, string name, out bool textured)
        {
            textured = false;
            if (name == null) return null;
            var fab = FabMaterials.Create(r, name, $"{r.Dir}/Materials/Proto/M_{name}.mat");
            if (fab != null) { textured = true; return fab; }
            if (r.Materials.TryGetValue(name, out var regionMat))
            {
                textured = r.MaterialDefs.TryGetValue(name, out var d) && d.Get("texture") != null;
                if (d != null)
                {
                    WorldPbrMaterials.Channels(d, name, out bool pbrUv0, out _, out _);   // ADR 0022: mesh UV in metres
                    textured |= pbrUv0;
                }
                return regionMat;
            }
            var info = g.Materials.FirstOrDefault(m => m.Name == name);
            textured = info != null && info.HasBaseColorTexture;
            if (s_ProtoMats.TryGetValue(name, out var cached) && cached != null) return cached;
            string art = Path.Combine(EditorTools.RepoRoot, "art-source", "world");
            string png = null;
            bool sign = name.StartsWith("sign_");
            if (sign) png = WorldLibrary.Resolve(r.Region, "signs", name.Substring(5) + ".png");
            else if (info?.BaseColorImageName != null) png = Path.Combine(art, "vegetation", info.BaseColorImageName + ".png");
            Texture2D tex = null;
            if (png != null)
            {
                if (File.Exists(png)) tex = ImportTexture(r, png, clamp: sign || name.StartsWith("impostor_"));
                else Debug.LogWarning($"[IMPORT] {name}: texture {png} missing");
            }
            // Impostors (ADR 0023): N views + view-space normal / sky visibility, drawn by Kamion/Vegetation _IMPOSTOR.
            if (name.StartsWith("impostor_") && png != null)
            {
                string npng = Path.Combine(Path.GetDirectoryName(png), Path.GetFileNameWithoutExtension(png) + "_n.png");
                var tm = Obj(Obj(Parse(File.ReadAllText(Path.Combine(art, "vegetation", "trees_meta.json")))).Get("trees"));
                float views = tm.Get(name.Substring("impostor_".Length)) is Dictionary<string, object> e && e.Get("impostor_views") != null
                    ? (float)Num(e.Get("impostor_views")) : 1f;
                if (File.Exists(npng) && views > 1f)
                {
                    var vm = VegetationMaterial($"{r.Dir}/Materials/Proto/M_{name}.mat", tex, ImportTexture(r, npng, clamp: true, linear: true),
                        "_IMPOSTOR", new Vector4(views, ImpostorVisibility.x, ImpostorVisibility.y, 0f), info != null ? info.AlphaCutoff : 0.5f);
                    vm.SetColor("_BaseColor", FoliageTint(name).gamma);   // colour properties are sRGB
                    s_ProtoMats[name] = vm;
                    return vm;
                }
                Debug.LogWarning($"[IMPORT] {name}: no multi-view bake ({npng}) - drawn as a flat card");
            }
            bool foliage = name.StartsWith("leaves_") || name.StartsWith("impostor_");
            bool clip = foliage || sign || (info != null && info.AlphaMode != "OPAQUE");
            bool twoSided = foliage || name == "bark_twig";
            float rough = foliage ? 0.75f : sign ? 0.45f : 0.9f;
            var baseCol = info != null ? info.BaseColorFactor.linear : Color.white;   // glTF factors are linear
            if (foliage) baseCol *= FoliageTint(name);
            var mat = RegionImporter.LitMaterial($"{r.Dir}/Materials/Proto/M_{name}.mat", new Color(baseCol.r, baseCol.g, baseCol.b), rough, 0f, tex, clip,
                info != null ? info.AlphaCutoff : 0.5f, twoSided, null);
            s_ProtoMats[name] = mat;
            return mat;
        }

        static Dictionary<string, object> s_FoliageTint;

        /// <summary>
        /// ADR 0339 r2: linear albedo multiplier of a species' leaf cards ("leaves_&lt;species&gt;") and impostors
        /// ("impostor_tree_&lt;species&gt;_&lt;variant&gt;") from trees_meta.json "foliage_tint" (make_trees.py
        /// FOLIAGE_TINT); white when the library has none. Both LODs take the same factor, so the switch stays seamless.
        /// </summary>
        static Color FoliageTint(string name)
        {
            if (s_FoliageTint == null)
            {
                string meta = Path.Combine(EditorTools.RepoRoot, "art-source", "world", "vegetation", "trees_meta.json");
                s_FoliageTint = File.Exists(meta) && Obj(Parse(File.ReadAllText(meta))).Get("foliage_tint") is Dictionary<string, object> d
                    ? d : new Dictionary<string, object>();
            }
            string sp = null;
            if (name.StartsWith("leaves_")) sp = name.Substring("leaves_".Length);
            else if (name.StartsWith("impostor_tree_"))
            {
                sp = name.Substring("impostor_tree_".Length);
                int us = sp.LastIndexOf('_');
                if (us > 0) sp = sp.Substring(0, us);
            }
            if (sp == null || !(s_FoliageTint.Get(sp) is List<object> c) || c.Count < 3) return Color.white;
            return new Color((float)Num(c[0]), (float)Num(c[1]), (float)Num(c[2]), 1f);
        }

        /// <summary>
        /// Sky-visibility strength of the impostor bake (Kamion/Vegetation _Impostor.y ambient, .z sun). Chosen so that the
        /// impostor crown matches the LOD1 cards (no occlusion term) in mean luminance at the switch distance:
        /// WORKING_VALUE, measured in artifacts/vqa (ADR 0023 table).
        /// </summary>
        public static readonly Vector2 ImpostorVisibility = new Vector2(0.45f, 0.25f);
        /// <summary>ADR0088: direct-only bake omits transmitted / multiply scattered leaf light. WORKING_VALUE.</summary>
        public static readonly Vector2 EdgeVisibility = new Vector2(1.0f, 0.6f);

        /// <summary>Kamion/Vegetation material asset (impostor / HLOD edge variant), alpha-to-coverage, double sided, instanced.</summary>
        public static Material VegetationMaterial(string path, Texture2D tex, Texture2D normalOcc, string keyword, Vector4 impostor, float cutoff)
        {
            var shader = Shader.Find("Kamion/Vegetation");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.shaderKeywords = new string[0];
            mat.EnableKeyword(keyword);
            mat.EnableKeyword("_ALPHATEST_ON");      // WorldInstances.IsFoliage / SetLeafAlphaToCoverage
            mat.enableInstancing = true;
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_NormalOcc", normalOcc);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetVector("_Impostor", impostor);
            VegetationCanopyPolicy.Apply(mat);
            mat.SetFloat("_Cutoff", cutoff);
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_AlphaToMask", 1f);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Copies an art-source PNG into the generated textures folder with mobile import settings.</summary>
        /// <summary>
        /// ADR 0239 fallback (review s23 P1): the shader, or null when it is missing OR has a compile error. Shader.Find
        /// also returns a shader that failed to compile - the fence then rendered magenta and its texture lost the
        /// coverage-preserving mips (c-regen2-s23). Null keeps URP Lit and the s20 mips.
        /// </summary>
        public static Shader UsableShaderOrNull(Shader shader)
        {
            if (shader == null) return null;
            if (!ShaderUtil.ShaderHasError(shader)) return shader;
            Debug.LogWarning($"[IMPORT] shader '{shader.name}' has compile errors - fallback path used (ADR 0239)");
            return null;
        }

        /// <summary>Kamion/World FenceMesh when it exists and compiles; the one lookup both importers use.</summary>
        public static Shader FenceShaderOrNull() => UsableShaderOrNull(Shader.Find(Game.Rendering.FenceMeshCoverage.ShaderName));

        /// <summary>PC importer of the tree impostor atlases (impostor_tree_*.png / _n.png; ImpostorAtlasAudit measures it).</summary>
        public const TextureImporterNPOTScale ImpostorNpotScale = TextureImporterNPOTScale.ToNearest;
        public const int ImpostorMaxSize = 2048;
        /// <summary>_n (normal + sky visibility) at half the albedo resolution on the GPU, as ADR 0023 (smooth crown normals).</summary>
        public const int ImpostorNormalMaxSize = 1024;

        public static Texture2D ImportTexture(RegionImporter.Result r, string png, bool clamp, bool linear = false)
        {
            string file = Path.GetFileName(png);
            bool fenceCoverage = Game.Rendering.FenceMeshCoverage.IsFenceMeshTexture(file) && FenceShaderOrNull() != null;
            string dst = RegionImporter.SharedTexture(r, png, file, $"instance|{clamp}|{linear}|{fenceCoverage}");
            var ti = (TextureImporter)AssetImporter.GetAtPath(dst);
            bool alpha = !linear && (file.StartsWith("leaves_") || file.StartsWith("impostor_") || file.StartsWith("fence_") || file.StartsWith("dock_") || !file.StartsWith("bark_"));
            bool text = file.StartsWith("dock_") || file.Contains("-");   // sign faces (A-7, B-33_30, E-2_*) and dock numbers: legible
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = !linear;          // normal / visibility maps (_n.png) are data
            ti.mipmapEnabled = true;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = alpha;
            // ADR 0239 (B-082): the welded fence mesh gets plain box mips - its shader (Kamion/World FenceMesh) spends the
            // mean alpha as coverage (sharp wires near, a ~15 % veil far). History: coverage-preserving mips + cutoff drew
            // a white moire lattice at 40 m on Low (review 0179, P11-094); plain mips + cutoff (ADR 0185) lost the mesh
            // from ~10 m (s20 lead, kwadrat-park-gate Low). Without the shader the old moire variant stays.
            ti.mipMapsPreserveCoverage = Game.Rendering.FenceMeshCoverage.PreserveCoverageMips(file, alpha, fenceCoverage);
            if (fenceCoverage) ti.mipmapFilter = TextureImporterMipFilter.BoxFilter;   // no Kaiser ringing in the alpha
            ti.alphaTestReferenceValue = 0.5f;
            ti.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            // Forest HLOD edge walls tile along the edge (u) but not vertically: with v repeating, the filter / mips at the
            // wall top (v = 1) fetched the opaque bottom rows (trunks, floor) and drew dotted arcs along every wall top in
            // the sky (review r4 / v3.3 README "kropkowane łuki"; ADR 0023).
            // ADR 0330 r2 (neon-farfield2-s24): 8x aniso + Kaiser mips eliminate grazing-angle painterly blur on far curtains;
            // PC preserves full 1024x4096 height of forest_edge_mixed_far_atlas while Android keeps 1024/2048.
            bool forestEdge = file.StartsWith("forest_edge");
            bool farAtlas = file.StartsWith("forest_edge_mixed_far_atlas");
            if (forestEdge)
            {
                ti.wrapModeU = TextureWrapMode.Repeat;
                ti.wrapModeV = TextureWrapMode.Clamp;
                if (!linear) ti.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            }
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = forestEdge ? 8 : (text ? 4 : 2);
            bool treeImpostor = file.StartsWith("impostor_tree_", StringComparison.Ordinal);
            ti.maxTextureSize = farAtlas && !linear ? 4096 : treeImpostor ? (linear ? ImpostorNormalMaxSize : ImpostorMaxSize) : 2048;
            // explicit: NPOT atlases with npotScale None are stored uncompressed (ADR 0025). Tree impostors are power-of-two
            // since impostor-rebake-s24 (4096 x 1024 strip, _n 2048 x 512).
            ti.npotScale = treeImpostor ? ImpostorNpotScale : TextureImporterNPOTScale.ToNearest;
            ti.textureCompression = TextureImporterCompression.Compressed;
            if (treeImpostor && !linear)
            {
                ti.GetSourceTextureWidthAndHeight(out int sourceWidth, out _);
                const string group = Game.Rendering.PcGraphicsTiers.TreeImpostorAlbedoGroup;
                if (sourceWidth == 4096)
                {
                    ti.mipmapLimitGroupName = group;
                    ti.ignoreMipmapLimit = false;
                    ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                    {
                        name = "Standalone", overridden = true, maxTextureSize = 4096,
                        format = TextureImporterFormat.DXT5, crunchedCompression = false,
                    });
                }
                else if (ti.mipmapLimitGroupName == group)
                {
                    // A regenerated atlas can become smaller while retaining its existing importer.
                    ti.mipmapLimitGroupName = string.Empty;
                    ti.ClearPlatformTextureSettings("Standalone");
                }
            }
            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                // impostor atlases: 4096 x 1024 source -> 2048 x 512 on the phone (ADR 0023)
                // plot_kit (ADR 0114): one 2048 atlas carries every fence / garden texture of the house plots
                name = "Android", overridden = true, maxTextureSize = (file.StartsWith("impostor_") && !linear) || file.StartsWith("plot_kit") ? 2048 : 1024,
                format = text ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6,
                compressionQuality = 50,
            });
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
        }
    }
}
