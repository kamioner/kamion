using System;
using System.Collections.Generic;
using System.IO;
using Game.World;
using UnityEngine;
using static Game.World.Import.MiniJson;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        public readonly List<string> Q10ForestRecords = new();
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
        public int Q10ForestCandidates;
#endif
        public int Q10ForestCanopy, Q10ForestShrubs, Q10ForestTufts, Q10ForestBark;

        const int Q10ForestShrubSlot = 0, Q10ForestTuftSlot = 1, Q10ForestBarkSlot = 2;
        static readonly Dictionary<string, Q10ForestAtlas> q10ForestAtlas = new();
        bool[] q10PinePrototypes;

        sealed class Q10ForestAtlas
        {
            public Texture2D texture;
            public int users;
            public bool owned;
        }

        sealed class Q10ForestHold : MonoBehaviour
        {
            public string[] keys;
            void OnDestroy()
            {
                if (keys == null) return;
                foreach (var key in keys) Q10ForestRelease(key);
                keys = null;
            }
        }

        readonly struct Q10Canopy
        {
            public readonly int X, Z;
            public readonly KtlForest.Seed Seed;
            public readonly float Yaw;
            public Q10Canopy(int x, int z, KtlForest.Seed seed, float yaw)
            {
                X = x; Z = z; Seed = seed; Yaw = yaw;
            }
        }

        static void Q10ForestRelease(string key)
        {
            if (!q10ForestAtlas.TryGetValue(key, out var entry)) return;
            if (--entry.users != 0) return;
            q10ForestAtlas.Remove(key);
            if (entry.owned && entry.texture) Release(entry.texture);
        }

        IEnumerable<int> Q10ForestTextureSteps(string key, string resource, string[] paths, Action<Texture2D> done)
        {
            if (!q10ForestAtlas.TryGetValue(key, out var entry) || !entry.texture)
            {
                Texture2D tex = null;
                bool owned = false;
                Texture2D loaded;
                if (streaming)
                {
                    var req = Resources.LoadAsync<Texture2D>(resource);
                    while (!req.isDone) yield return 0;
                    loaded = req.asset as Texture2D;
                }
                else loaded = Resources.Load<Texture2D>(resource);
                if (loaded)
                {
                    tex = loaded;
                }
                else
                {
                    byte[] png = null;
                    foreach (var path in paths)
                    {
                        if (string.IsNullOrEmpty(path) || !File.Exists(path)) continue;
                        png = File.ReadAllBytes(path);
                        break;
                    }
                    if (png == null) throw new FileNotFoundException(key);
                    tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                    if (!tex.LoadImage(png, false))
                    {
                        Release(tex);
                        throw new InvalidDataException(key);
                    }
                    tex = Q10ForestLimit(tex, 1024);
                    tex.name = resource;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Trilinear;
                    tex.Apply(true, true);
                    owned = true;
                }
                q10ForestAtlas[key] = entry = new Q10ForestAtlas { texture = tex, owned = owned };
            }
            entry.users++;
            done(entry.texture);
        }

        static Texture2D Q10ForestLimit(Texture2D source, int maxSide)
        {
            int w = source.width, h = source.height;
            if (w <= maxSide && h <= maxSide) return source;
            while (w > maxSide || h > maxSide)
            {
                w = Math.Max(1, w / 2);
                h = Math.Max(1, h / 2);
            }
            var src = source.GetPixels32();
            int sw = source.width, sh = source.height;
            var dst = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int x0 = x * sw / w, x1 = Math.Max(x0 + 1, (x + 1) * sw / w);
                int y0 = y * sh / h, y1 = Math.Max(y0 + 1, (y + 1) * sh / h);
                int r = 0, g = 0, b = 0, a = 0, n = 0;
                for (int yy = y0; yy < y1 && yy < sh; yy++)
                for (int xx = x0; xx < x1 && xx < sw; xx++)
                {
                    var c = src[yy * sw + xx];
                    r += c.r; g += c.g; b += c.b; a += c.a; n++;
                }
                dst[y * w + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / n));
            }
            var scaled = new Texture2D(w, h, TextureFormat.RGBA32, true);
            scaled.SetPixels32(dst);
            Release(source);
            return scaled;
        }

        static string[] Q10ForestPaths(string file, string artRelative)
        {
            var list = new List<string>
            {
                Path.Combine(Vegetation, "Q10Forest", file),
                Path.Combine(Application.streamingAssetsPath, "KTLVegetation", "Q10Forest", file)
            };
            if (Application.isEditor)
                list.Add(Path.GetFullPath(Path.Combine(Application.dataPath, artRelative)));
            return list.ToArray();
        }

        Material Q10ForestMaterial(string label, Texture2D texture, bool clip, float cull = 0f)
        {
            var mat = Surface(label, Color.white);
            mat.mainTexture = texture;
            mat.SetFloat("_Cull", cull);
            mat.SetFloat("_Smoothness", 0.08f);
            if (clip)
            {
                mat.SetFloat("_AlphaClip", 1);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.renderQueue = 2450;
            }
            return mat;
        }

        Mesh Q10ForestCards(string name, float width, float height, float v0, float v1, int columns, int column)
        {
            var mesh = Own(new Mesh { name = name });
            var g = new Geometry();
            var uv = new List<Vector2>();
            float u0 = column / (float)columns, u1 = (column + 1) / (float)columns;
            for (int view = 0; view < 2; view++)
            {
                Vector3 x = (view == 0 ? Vector3.right : Vector3.forward) * (width * 0.5f);
                g.Quad(-x, -x + Vector3.up * height, x + Vector3.up * height, x);
                uv.Add(new Vector2(u0, v0)); uv.Add(new Vector2(u0, v1));
                uv.Add(new Vector2(u1, v1)); uv.Add(new Vector2(u1, v0));
            }
            mesh.SetVertices(g.points);
            mesh.SetTriangles(g.indices, 0);
            mesh.SetUVs(0, uv);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }

        Mesh Q10ForestCollar()
        {
            var mesh = Own(new Mesh { name = "tree_q10_bark" });
            var g = new Geometry();
            var uv = new List<Vector2>();
            const int n = 8;
            const float r = 0.18f, h = 0.55f; // WORKING_VALUE trunk collar
            for (int k = 0; k < n; k++)
            {
                float a0 = k * Mathf.PI * 2f / n, a1 = (k + 1) * Mathf.PI * 2f / n;
                var p0 = new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r);
                var p1 = new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
                g.Quad(p0, p0 + Vector3.up * h, p1 + Vector3.up * h, p1);
                float u0 = k / (float)n, u1 = (k + 1) / (float)n;
                uv.Add(new Vector2(u0, 0)); uv.Add(new Vector2(u0, 1));
                uv.Add(new Vector2(u1, 1)); uv.Add(new Vector2(u1, 0));
            }
            mesh.SetVertices(g.points);
            mesh.SetTriangles(g.indices, 0);
            mesh.SetUVs(0, uv);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }

        // Main thread. Adds three prototypes after the PTS1 library, yielding between steps
        // to stay compatible with codex-ktl-q9-wydajnosc-s25 frame-budget splitting.
        IEnumerable<int> Q10ForestAttachSteps(WorldInstanceSet lib, int n, float[] href, Action<int, float[]> done)
        {
            q10PinePrototypes = new bool[n];
            for (int i = 0; i < n; i++)
                q10PinePrototypes[i] = Q10ForestMath.IsPineName(lib.prototypes[i]?.name);

            Texture2D tufts = null, bark = null;
            foreach (var _ in Q10ForestTextureSteps("tufts", "Q10ForestTufts",
                Q10ForestPaths("Q10ForestTufts.png", "../../art-source/world/textures/verge_tufts.png"),
                t => tufts = t))
                yield return 0;
            yield return 0;
            foreach (var _ in Q10ForestTextureSteps("bark", "Q10ForestBark",
                Q10ForestPaths("Q10ForestBark.png", "../../art-source/world/vegetation/bark_pine.png"),
                t => bark = t))
                yield return 0;
            yield return 0;

            var hold = gameObject.AddComponent<Q10ForestHold>();
            hold.keys = new[] { "tufts", "bark" };

            int extra = 3;
            Array.Resize(ref lib.materials, lib.materials.Length + extra);
            Array.Resize(ref lib.prototypes, n + extra);
            Array.Resize(ref href, n + extra);
            int mat0 = lib.materials.Length - extra;

            lib.materials[mat0 + Q10ForestShrubSlot] = Q10ForestMaterial("Q10ForestShrub", tufts, true, 0f);
            lib.materials[mat0 + Q10ForestTuftSlot] = Q10ForestMaterial("Q10ForestTuft", tufts, true, 0f);
            lib.materials[mat0 + Q10ForestBarkSlot] = Q10ForestMaterial("Q10ForestBark", bark, false, 2f);
            yield return 0;

            // verge_tufts.png: V_TALL (0.25..0.50) cell 6 = mugwort bush; V_SHORT (0.00..0.25) cell 0 = tuft.
            // Never sample V_MAIZE (0.50..1.00) as forest undergrowth.
            var shrub = Q10ForestCards("tree_shrub_q10",
                Q10ForestMath.ShrubWidthM, Q10ForestMath.ShrubHeightM,
                Q10ForestMath.ShrubV0, Q10ForestMath.ShrubV1,
                Q10ForestMath.ShrubCols, Q10ForestMath.ShrubCol);
            yield return 0;
            var tuft = Q10ForestCards("tree_floor_q10",
                Q10ForestMath.TuftWidthM, Q10ForestMath.TuftHeightM,
                Q10ForestMath.TuftV0, Q10ForestMath.TuftV1,
                Q10ForestMath.TuftCols, Q10ForestMath.TuftCol);
            yield return 0;
            var collar = Q10ForestCollar();
            lib.prototypes[n + Q10ForestShrubSlot] = new WorldInstanceSet.Prototype
            {
                name = "tree_shrub_q10", lods = new[] { shrub }, lodEndM = new[] { Q10ForestMath.ShrubCullM },
                materialStart = new[] { mat0 + Q10ForestShrubSlot }, shadowLodMask = 1
            };
            lib.prototypes[n + Q10ForestTuftSlot] = new WorldInstanceSet.Prototype
            {
                name = "tree_floor_q10", lods = new[] { tuft }, lodEndM = new[] { Q10ForestMath.TuftCullM },
                materialStart = new[] { mat0 + Q10ForestTuftSlot }, shadowLodMask = 0
            };
            lib.prototypes[n + Q10ForestBarkSlot] = new WorldInstanceSet.Prototype
            {
                name = "tree_q10_bark", lods = new[] { collar }, lodEndM = new[] { Q10ForestMath.BarkCullM },
                materialStart = new[] { mat0 + Q10ForestBarkSlot }, shadowLodMask = 0
            };
            href[n + Q10ForestShrubSlot] = Q10ForestMath.ShrubHeightM;
            href[n + Q10ForestTuftSlot] = Q10ForestMath.TuftHeightM;
            href[n + Q10ForestBarkSlot] = 0.55f;
            done(n + extra, href);
        }

        float Q10ForestSlope(int x, int z)
        {
            int x0 = Math.Clamp(x - 2, -1023, 1023), x1 = Math.Clamp(x + 2, -1023, 1023);
            int z0 = Math.Clamp(z - 2, -1023, 1023), z1 = Math.Clamp(z + 2, -1023, 1023);
            float dx = (TrunkHeight(x1, z) - TrunkHeight(x0, z)) / Math.Max(1, x1 - x0);
            float dz = (TrunkHeight(x, z1) - TrunkHeight(x, z0)) / Math.Max(1, z1 - z0);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        bool Q10ForestOnRoad(float x, float z, float radius)
        {
            if (heights?.axes == null) return false;
            foreach (var item in heights.axes)
            {
                var edge = Obj(item);
                float half = (edge.TryGetValue("half_width_cm", out var width)
                    ? (float)Num(width) * .01f : KtlMargins.HalfWidth(Str(edge["highway"]))) + .75f + radius;
                Vector2 a = default;
                bool first = true;
                foreach (var pair in Arr(edge["coords_cm4"]))
                {
                    var xy = Arr(pair);
                    var b = new Vector2((float)Num(xy[0]) / 25f - 1024, (float)Num(xy[1]) / 25f - 1024);
                    if (!first)
                    {
                        var d = b - a;
                        float t = d.sqrMagnitude == 0 ? 0 : Mathf.Clamp01(Vector2.Dot(new Vector2(x, z) - a, d) / d.sqrMagnitude);
                        if ((new Vector2(x, z) - (a + d * t)).sqrMagnitude <= half * half) return true;
                    }
                    a = b;
                    first = false;
                }
            }
            return false;
        }

        void Q10ForestPaintRoad(bool[] mask, float extra)
        {
            if (heights?.axes == null) return;
            foreach (var item in heights.axes)
            {
                var edge = Obj(item);
                float half = (edge.TryGetValue("half_width_cm", out var width)
                    ? (float)Num(width) * .01f : KtlMargins.HalfWidth(Str(edge["highway"]))) + .75f + extra;
                Vector2 a = default;
                bool first = true;
                foreach (var pair in Arr(edge["coords_cm4"]))
                {
                    var xy = Arr(pair);
                    var b = new Vector2((float)Num(xy[0]) / 25f - 1024, (float)Num(xy[1]) / 25f - 1024);
                    if (!first)
                    {
                        float minX = Math.Min(a.x, b.x) - half, maxX = Math.Max(a.x, b.x) + half;
                        float minZ = Math.Min(a.y, b.y) - half, maxZ = Math.Max(a.y, b.y) + half;
                        int x0 = Math.Max(0, (int)((minX + 1023) / 2f));
                        int x1 = Math.Min(Q10ForestMath.Side - 1, (int)((maxX + 1023) / 2f) + 1);
                        int z0 = Math.Max(0, (int)((minZ + 1023) / 2f));
                        int z1 = Math.Min(Q10ForestMath.Side - 1, (int)((maxZ + 1023) / 2f) + 1);
                        var d = b - a;
                        float len2 = d.sqrMagnitude;
                        for (int tz = z0; tz <= z1; tz++)
                        for (int tx = x0; tx <= x1; tx++)
                        {
                            float px = tx * 2 - 1023, pz = tz * 2 - 1023;
                            float t = len2 == 0 ? 0 : Mathf.Clamp01(Vector2.Dot(new Vector2(px, pz) - a, d) / len2);
                            if ((new Vector2(px, pz) - (a + d * t)).sqrMagnitude <= half * half)
                                mask[tz * Q10ForestMath.Side + tx] = true;
                        }
                    }
                    a = b;
                    first = false;
                }
            }
        }

        static bool Q10ForestMaskHit(bool[] mask, float x, float z)
        {
            int tx = Q10ForestMath.Texel(Mathf.RoundToInt(x));
            int tz = Q10ForestMath.Texel(Mathf.RoundToInt(z));
            return (uint)tx < Q10ForestMath.Side && (uint)tz < Q10ForestMath.Side && mask[tz * Q10ForestMath.Side + tx];
        }

        bool Q10ForestBlocked(float x, float z, float radius) =>
            water.ExcludesTree(x, z) || Q10ForestOnRoad(x, z, radius) ||
            Mathf.Abs(x) > 1023.5f || Mathf.Abs(z) > 1023.5f;

        void Q10ForestCollect(List<Q10Canopy> canopy, SortedDictionary<int, List<Matrix4x4>> batches,
            ref int accepted, int protoCount, float[] href, out Q10ForestHlodMath.Layout hlodLayout)
        {
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
            Q10ForestRecords.Clear();
#endif
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
            Q10ForestCandidates = canopy.Count;
#endif
            Q10ForestCanopy = Q10ForestShrubs = Q10ForestTufts = Q10ForestBark = 0;
            var occupied = new bool[Q10ForestMath.Side * Q10ForestMath.Side];
            var forestRaw = new bool[Q10ForestMath.Side * Q10ForestMath.Side];
            foreach (var tree in canopy)
            {
                int tx = Q10ForestMath.Texel(tree.X), tz = Q10ForestMath.Texel(tree.Z);
                if ((uint)tx < Q10ForestMath.Side && (uint)tz < Q10ForestMath.Side)
                    occupied[tz * Q10ForestMath.Side + tx] = true;
            }
            for (int tz = 0; tz < Q10ForestMath.Side; tz++)
            for (int tx = 0; tx < Q10ForestMath.Side; tx++)
                forestRaw[tz * Q10ForestMath.Side + tx] = forest.IsForest(Q10ForestMath.LocalOdd(tx), Q10ForestMath.LocalOdd(tz));
            Q10ForestMath.FillSpacing(occupied);
            var road = new bool[Q10ForestMath.Side * Q10ForestMath.Side];
            var verge = new bool[Q10ForestMath.Side * Q10ForestMath.Side];
            Q10ForestPaintRoad(road, Q10ForestMath.TuftRoadPadM);
            Q10ForestPaintRoad(verge, Q10ForestMath.RoadTuftM);
            var shrubSeen = new HashSet<int>();
            var tuftSeen = new HashSet<int>();

            int originE = forestEast * 2, originN = forestNorth * 2;
            int added = accepted;
            int cellCount = Q10ForestHlodMath.CellsPerAxis * Q10ForestHlodMath.CellsPerAxis;
            var hlodTrees = new int[cellCount];
            var hlodHeightSum = new float[cellCount];

            // Pre-pass: classify interior forest candidates per 64 m cell so only cells with >= MinTrees
            // become HLOD cells; roadside/edge trees stay individual (ADR 0015).
            var treeEdge = new int[canopy.Count];
            var treeNearRoad = new bool[canopy.Count];
            var treeKeep = new bool[canopy.Count];
            var treeGround = new float[canopy.Count];
            var treeEmbed = new float[canopy.Count];
            var treeScaleArr = new float[canopy.Count];
            var treeForestMember = new bool[canopy.Count];
            for (int idx = 0; idx < canopy.Count; idx++)
            {
                var tree = canopy[idx];
                int tx = Q10ForestMath.Texel(tree.X), tz = Q10ForestMath.Texel(tree.Z);
                int edge = Q10ForestMath.MarginWithRoadM(occupied, road, tx, tz);
                uint hash = Q10ForestMath.Hash(forestEast + tx, forestNorth + tz, 1);
                bool nearRoad = Q10ForestMaskHit(verge, tree.X, tree.Z);
                float slope = Q10ForestSlope(tree.X, tree.Z);
                float ground = TrunkHeight(tree.X, tree.Z);
                float embed = Q10ForestMath.EmbedM(slope);
                bool keep = Q10ForestMath.KeepCanopy(edge, hash);
                float treeScale = tree.Seed.Height / href[tree.Seed.Prototype] * Q10ForestMath.HeightScale(edge, hash);
                treeEdge[idx] = edge;
                treeNearRoad[idx] = nearRoad;
                treeKeep[idx] = keep;
                treeGround[idx] = ground;
                treeEmbed[idx] = embed;
                treeScaleArr[idx] = treeScale;
                if (keep && edge > Q10ForestMath.EdgeFarM && !nearRoad)
                {
                    int cell = (tree.Z + 1024) / 64 * 32 + (tree.X + 1024) / 64;
                    hlodTrees[cell]++;
                    hlodHeightSum[cell] += tree.Seed.Height * Q10ForestMath.HeightScale(edge, hash);
                    treeForestMember[idx] = true;
                }
            }
            hlodLayout = Q10ForestHlodMath.BuildLayout(forestRaw, hlodTrees, hlodHeightSum, TrunkHeight);

            void Add(int proto, int x, int z, float y, float yaw, float scale, bool high, string layer)
            {
                int cell = (z + 1024) / 64 * 32 + (x + 1024) / 64;
                int key = ((cell * protoCount + proto) * 2 + (high ? 1 : 0)) * 2;
                if (!batches.TryGetValue(key, out var batch)) batches[key] = batch = new List<Matrix4x4>();
                batch.Add(Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0), Vector3.one * scale));
                added++;
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
                Q10ForestRecords.Add(Q10ForestMath.Id(
                    Q10ForestMath.AbsCm(originE, x), Q10ForestMath.AbsCm(originN, z), layer) +
                    "," + proto + "," + x + "," + y.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "," + z);
#endif
            }

            for (int idx = 0; idx < canopy.Count; idx++)
            {
                var tree = canopy[idx];
                int tx = Q10ForestMath.Texel(tree.X), tz = Q10ForestMath.Texel(tree.Z);
                int edge = treeEdge[idx];
                bool nearRoad = treeNearRoad[idx];
                bool keep = treeKeep[idx];
                float ground = treeGround[idx];
                float embed = treeEmbed[idx];
                float treeScale = treeScaleArr[idx];

                if (keep)
                {
                    int cell = (tree.Z + 1024) / 64 * 32 + (tree.X + 1024) / 64;
                    bool member = treeForestMember[idx] && hlodLayout.ActiveCellSet.Contains(cell);
                    int key = ((cell * protoCount + tree.Seed.Prototype) * 2 + (tree.Seed.High ? 1 : 0)) * 2 + (member ? 1 : 0);
                    if (!batches.TryGetValue(key, out var batch)) batches[key] = batch = new List<Matrix4x4>();
                    batch.Add(Matrix4x4.TRS(new Vector3(tree.X, ground - embed, tree.Z),
                        Quaternion.Euler(0, tree.Yaw, tree.Seed.Lean), Vector3.one * treeScale));
                    added++;
                    Q10ForestCanopy++;
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
                    Q10ForestRecords.Add(Q10ForestMath.Id(
                        Q10ForestMath.AbsCm(originE, tree.X), Q10ForestMath.AbsCm(originN, tree.Z), "canopy") +
                        "," + tree.Seed.Prototype + "," + tree.X + "," + (ground - embed).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "," + tree.Z);
#endif
                }

                uint h2 = Q10ForestMath.Hash(forestEast + tx, forestNorth + tz, 2);
                if (Q10ForestMath.WantShrub(edge, h2))
                {
                    int ox = Q10ForestMath.JitterOdd(tree.X, h2, 0);
                    int oz = Q10ForestMath.JitterOdd(tree.Z, h2, 4);
                    if (forest.IsForest(ox, oz) && !water.ExcludesTree(ox, oz) &&
                        !Q10ForestOnRoad(ox, oz, Q10ForestMath.ShrubRoadPadM) &&
                        Mathf.Abs(ox) <= 1023.5f && Mathf.Abs(oz) <= 1023.5f &&
                        shrubSeen.Add(Q10ForestMath.LayerKey(ox, oz)))
                    {
                        float gy = TrunkHeight(ox, oz);
                        Add(protoCount - 3 + Q10ForestShrubSlot, ox, oz, gy - 0.04f,
                            (h2 >> 8) * (360f / 16777216f), 0.85f + (h2 >> 16) % 40 / 100f, true, "shrub");
                        Q10ForestShrubs++;
                    }
                }

                uint h3 = Q10ForestMath.Hash(forestEast + tx, forestNorth + tz, 3);
                if (Q10ForestMath.WantTuft(edge, nearRoad, h3))
                {
                    int ox = Q10ForestMath.JitterOdd(tree.X, h3, 0);
                    int oz = Q10ForestMath.JitterOdd(tree.Z, h3, 3);
                    if (forest.IsForest(ox, oz) && !water.ExcludesTree(ox, oz) &&
                        !Q10ForestMaskHit(road, ox, oz) &&
                        Mathf.Abs(ox) <= 1023.5f && Mathf.Abs(oz) <= 1023.5f &&
                        tuftSeen.Add(Q10ForestMath.LayerKey(ox, oz)))
                    {
                        float gy = TrunkHeight(ox, oz);
                        Add(protoCount - 3 + Q10ForestTuftSlot, ox, oz, gy - 0.02f,
                            (h3 >> 8) * (360f / 16777216f), 0.9f + (h3 >> 20) % 30 / 100f, true, "tuft");
                        Q10ForestTufts++;
                    }
                }

                bool isPine = q10PinePrototypes != null && (uint)tree.Seed.Prototype < q10PinePrototypes.Length &&
                    q10PinePrototypes[tree.Seed.Prototype];
                if (keep && isPine && Q10ForestMath.WantBark(edge, nearRoad) &&
                    !water.ExcludesTree(tree.X, tree.Z) && !Q10ForestMaskHit(road, tree.X, tree.Z))
                {
                    float collarScale = Mathf.Clamp(treeScale, 0.45f, 1f);
                    Add(protoCount - 3 + Q10ForestBarkSlot, tree.X, tree.Z, ground - embed,
                        tree.Yaw, collarScale, true, "bark");
                    Q10ForestBark++;
                }
            }
            accepted = added;
        }
    }
}
