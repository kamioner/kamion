using System;
using System.Collections.Generic;
using System.IO;
using Game.World;
using UnityEngine;

namespace TileLab
{
    /// <summary>Adapter for decoded KTL runs. WorldInstances owns LOD selection and draw batching.</summary>
    public static class PointRenderer
    {
        // Cell is a tile-local 64 m grid key. Prototype includes the resolved variant.
        // ForestId is the explicit canopy membership ("fc"), never inferred from a tree name.
        public readonly struct PointRun
        {
            public readonly long Cell;
            public readonly int Prototype, Count;
            public readonly string ForestId;
            public readonly bool HighOnly;

            public PointRun(long cell, int prototype, int count, string forestId = null, bool highOnly = false)
            {
                Cell = cell;
                Prototype = prototype;
                Count = count;
                ForestId = forestId;
                HighOnly = highOnly;
            }
        }

        // Main thread. Matrices (E,U,N) transfer to the result in input order: thinning uses
        // absolute indices. Supply tile-local HLODs with material offsets into the same library.
        // The caller destroys the returned set on unload, never the shared meshes/materials.
        public static WorldInstanceSet Build(WorldInstanceSet library, IReadOnlyList<PointRun> source,
            Matrix4x4[] matrices, WorldInstanceSet canopy = null)
        {
            WorldInstanceSet result = null;
            foreach (var _ in BuildSlices(library, source, matrices, value => result = value, canopy)) { }
            return result;
        }

        // Main-thread iterator. The caller decides when to suspend between batches.
        public static IEnumerable<int> BuildSlices(WorldInstanceSet library, IReadOnlyList<PointRun> source,
            Matrix4x4[] matrices, Action<WorldInstanceSet> publish, WorldInstanceSet canopy = null)
        {
            if (publish == null) throw new ArgumentNullException(nameof(publish));
            if (library == null || source == null || matrices == null)
                throw new ArgumentException("Missing KTL point data");
            ValidateLibrary(library);
            if (canopy == null) canopy = library;
            var ids = new Dictionary<string, int>(StringComparer.Ordinal);
            var remaining = new int[canopy.hlodGroups.Length];
            for (int i = 0; i < canopy.hlods.Length; i++)
            {
                var h = canopy.hlods[i];
                if ((uint)h.group < remaining.Length) remaining[h.group]++;
                if (!string.IsNullOrEmpty(h.id) && !ids.TryAdd(h.id, i))
                    throw new InvalidDataException($"Duplicate canopy {h.id}");
            }

            var bounds = new Bounds[library.prototypes.Length];
            var cached = new bool[bounds.Length];
            var cells = new List<WorldInstanceSet.Cell>();
            var runs = new WorldInstanceSet.Run[source.Count];
            int runCount = 0;
            var hlods = new List<WorldInstanceSet.Hlod>();
            var seen = new HashSet<long>();
            int start = 0;
            for (int i = 0; i < source.Count;)
            {
                long key = source[i].Cell;
                if (!seen.Add(key)) throw new InvalidDataException($"Non-contiguous cell {key}");
                var cell = new WorldInstanceSet.Cell { runStart = runCount };
                string forest = null;
                int trees = 0;
                do
                {
                    var r = source[i++];
                    int p = r.Prototype;
                    if ((uint)p >= bounds.Length || r.Count <= 0 || r.Count > matrices.Length - start)
                        throw new InvalidDataException($"Invalid point run {i - 1} in cell {key}");
                    if (!cached[p])
                    {
                        var lods = library.prototypes[p]?.lods;
                        if (lods == null || lods.Length == 0)
                            throw new InvalidDataException($"Missing prototype {p}");
                        for (int l = 0; l < lods.Length; l++)
                        {
                            if (lods[l] == null) throw new InvalidDataException($"Missing mesh {p}/{l}");
                            if (l == 0) bounds[p] = lods[l].bounds;
                            else bounds[p].Encapsulate(lods[l].bounds);
                        }
                        cached[p] = true;
                    }
                    bool member = !string.IsNullOrEmpty(r.ForestId);
                    if (member)
                    {
                        if (forest != null && forest != r.ForestId)
                            throw new InvalidDataException($"Multiple canopies in cell {key}");
                        forest = r.ForestId;
                        trees += r.Count;
                    }
                    for (int j = start; j < start + r.Count; j++)
                    {
                        if ((j & 127) == 0) yield return j;
                        var box = Transform(bounds[p], matrices[j]);
                        if (runCount == cell.runStart && j == start) cell.bounds = box;
                        else cell.bounds.Encapsulate(box);
                    }
                    var run = new WorldInstanceSet.Run { prototype = p, start = start, count = r.Count,
                        forest = member, highOnly = r.HighOnly };
                    // Q10-06 undergrowth stays in its own run so canopy thinning cannot drop a whole edge row.
                    if (runCount > cell.runStart && runs[runCount - 1].prototype == p &&
                        runs[runCount - 1].forest == member && runs[runCount - 1].highOnly == r.HighOnly)
                    {
                        run.start = runs[runCount - 1].start;
                        run.count += runs[runCount - 1].count;
                        runs[runCount - 1] = run;
                    }
                    else runs[runCount++] = run;
                    start += r.Count;
                } while (i < source.Count && source[i].Cell == key);

                cell.runCount = runCount - cell.runStart;
                // WorldInstances suppresses forest runs even for a null HLOD mesh.
                // Only attach a complete replacement, otherwise keep individual trees.
                if (forest != null && ids.TryGetValue(forest, out int index))
                {
                    if (index < 0) throw new InvalidDataException($"Canopy {forest} spans multiple cells");
                    ids[forest] = -1;
                    var h = canopy.hlods[index];
                    if (h.trees == trees && Drawable(h.mesh, h.materialStart, library.materials))
                    {
                        cell.bounds.Encapsulate(h.mesh.bounds);
                        hlods.Add(new WorldInstanceSet.Hlod { id = h.id, mesh = h.mesh,
                            materialStart = h.materialStart, trees = trees, group = h.group });
                        cell.hlod = hlods.Count;
                        if ((uint)h.group < remaining.Length) remaining[h.group]--;
                    }
                }
                cells.Add(cell);
            }
            if (start != matrices.Length) throw new InvalidDataException("Unclaimed point matrices");

            // Group meshes are drawn independently of cell visibility. Exclude partial chunks.
            var groups = new List<WorldInstanceSet.HlodGroup>();
            var remap = new Dictionary<int, int>();
            foreach (var h in hlods)
            {
                int g = h.group;
                h.group = -1;
                if ((uint)g >= remaining.Length || remaining[g] != 0) continue;
                if (!remap.TryGetValue(g, out int slot))
                {
                    var group = canopy.hlodGroups[g];
                    if (group == null || !Drawable(group.mesh, group.materialStart, library.materials)) continue;
                    remap.Add(g, slot = groups.Count);
                    groups.Add(group);
                }
                h.group = slot;
            }

            var set = ScriptableObject.CreateInstance<WorldInstanceSet>();
            set.prototypes = library.prototypes;
            set.materials = library.materials;
            set.noShadowMaterials = library.noShadowMaterials;
            set.matrices = matrices;
            set.cells = cells.ToArray();
            if (runCount != runs.Length) Array.Resize(ref runs, runCount);
            set.runs = runs;
            set.hlods = hlods.ToArray();
            set.hlodGroups = groups.ToArray();
            publish(set);
        }

        // Main thread. Every prototype submesh needs a material with an albedo map.
        public static void ValidateLibrary(WorldInstanceSet library)
        {
            if (library == null || library.prototypes == null || library.materials == null)
                throw new InvalidDataException("Missing KTL prototype library");
            for (int p = 0; p < library.prototypes.Length; p++)
            {
                var proto = library.prototypes[p];
                if (proto == null || proto.lods == null || proto.lods.Length == 0 || proto.lods[0] == null)
                    throw new InvalidDataException($"Missing prototype {p}");
                var mesh = proto.lods[0];
                int start = proto.materialStart != null && proto.materialStart.Length > 0 ? proto.materialStart[0] : p;
                if (!Drawable(mesh, start, library.materials))
                    throw new InvalidDataException($"Prototype {proto.name} has no drawable materials");
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var mat = library.materials[start + s];
                    if (mat == null || mat.mainTexture == null && mat.GetTexture("_MainTex") == null)
                        throw new InvalidDataException($"Prototype {proto.name} submesh {s} has no albedo");
                    if (!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                        throw new InvalidDataException($"Prototype {proto.name} has no UVs");
                }
            }
        }

        static bool Drawable(Mesh mesh, int first, Material[] materials)
        {
            if (mesh == null || mesh.vertexCount == 0 || first < 0) return false;
            int n = mesh.subMeshCount;
            if (n == 0 || first > materials.Length - n) return false;
            for (int i = 0; i < n; i++) if (materials[first + i] == null) return false;
            return true;
        }

        // |M| * extents encloses rotated, tilted and non-uniformly scaled meshes.
        static Bounds Transform(Bounds b, Matrix4x4 m)
        {
            var e = b.extents;
            return new Bounds(m.MultiplyPoint3x4(b.center), 2f * new Vector3(
                Mathf.Abs(m.m00)*e.x + Mathf.Abs(m.m01)*e.y + Mathf.Abs(m.m02)*e.z,
                Mathf.Abs(m.m10)*e.x + Mathf.Abs(m.m11)*e.y + Mathf.Abs(m.m12)*e.z,
                Mathf.Abs(m.m20)*e.x + Mathf.Abs(m.m21)*e.y + Mathf.Abs(m.m22)*e.z));
        }
    }
}
