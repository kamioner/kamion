using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TileLab
{
    // Q10-05 (docs/ktl-q10/05.md): Kamion/World Water publication helper for KTL lab tiles.
    // Reuses the existing Environment/Shaders/WorldWater.shader via a serialized Resources template
    // (Q10Water.mat) so player builds include the shader and its _KAMION_WORLD_DETAIL multi_compile
    // variants without modifying ProjectSettings/GraphicsSettings.asset or shared shaders.
    // Replaces unused mesh.normals (12 B/v) with UV0 (8 B/v) + COLOR_0 (4 B/v) -> 0 B/v net delta.
    // All optical tuning values are WORKING_VALUE from ADR 0213 / ADR 0324 / build_world.py /
    // streetscape/water.py (see helium-las-woda-parametry-s25).
    public static class Q10Water
    {
        public const string ShaderName = "Kamion/World Water";
        public const string ResourceKey = "Q10Water";

        // Matches WorldWater.shader contract: UV0 = local metres (E, N),
        // COLOR_0 = (shore / 8 m, depth / 1.5 m, flow E * 0.5 + 0.5, flow N * 0.5 + 0.5).
        public const double TileHalfSizeM = 1024.0;
        public const double TileSizeM = 2048.0;
        public const double UnitsPerMetre = 25.0; // KtlWaterGeometry 4 cm integer units
        public const int MaxUnit = 51200;

        public const double ShoreRangeM = 8.0;
        public const double DepthScaleM = 1.5;
        public const double BedDepth0M = 0.12;   // streetscape/water.py BED0_M
        public const double BedSlope = 0.35;     // streetscape/water.py BED_SLOPE
        public const double MaxDepthM = 1.20;    // streetscape/water.py DEPTH_M["river"]
        // KTL Section 3 stores water polygons without flow vectors; 128/255 (~0.5) triggers
        // WorldWater.shader's neutral gentle drift float2(0.35, 0.2) (WORKING_VALUE).
        public const byte NeutralFlow = 128;

        // WORKING_VALUE parameters matching RegionImporter.WaterMaterial / build_world.py (ADR 0213/0324).
        // Linear colours set via SetVector to avoid sRGB/linear conversion ambiguity.
        public static readonly Vector4 BaseColorLinear = new Vector4(0.120f, 0.120f, 0.115f, 1f);
        public static readonly Vector4 ShallowColorLinear = new Vector4(0.150f, 0.145f, 0.115f, 1f);
        public static readonly Vector4 BankTintLinear = new Vector4(0.050f, 0.065f, 0.035f, 1f);
        // sRGB (0.36, 0.33, 0.26) from WorldWater.shader (commit 755f52a9ec) converted to linear.
        public static readonly Vector4 BedColorLinear = new Vector4(0.1070f, 0.0887f, 0.0545f, 1f);

        public const float Reflect = 0.80f;
        public const float ReflectLow = 0.70f;
        public const float FlowSpeed = 0.25f;
        public const float FlowCycle = 6.0f;
        public const float RippleScale = 2.4f;
        public const float RippleStrength = 0.06f; // WORKING_VALUE: readable ripples within 0-140 m
        public const float Smoothness = 0.93f;
        public const float BankHorizon = 0.10f;
        public const float Extinction = 1.6f;      // commit 84423d02c2
        public const float GustScale = 42.0f;      // ADR 0324
        public const float GustAmount = 0.70f;     // ADR 0324

        // True shoreline classification threshold against KtlWater.BankFraction (2 m margin).
        // 0.02 = 4 cm tolerance for float round-trip through KtlWater.Build.
        const double ShoreMatchFraction = 0.02;
        const int ShoreGridCells = 256;
        const double ShoreCellM = TileSizeM / ShoreGridCells; // 8.0 m
        const double ShoreCellHalfDiagM = 5.656854249492381;  // 4 * sqrt(2)

        public static readonly string[] RequiredProperties =
        {
            "_BaseColor", "_ShallowColor", "_Reflect", "_ReflectLow",
            "_FlowSpeed", "_FlowCycle", "_RippleScale", "_RippleStrength",
            "_Smoothness", "_BankTint", "_BankHorizon",
            "_BedColor", "_Extinction", "_GustScale", "_GustAmount"
        };

        public static IEnumerable<int> LoadMaterial(bool streaming, Action<Material> ready)
        {
            Material template;
            if (streaming)
            {
                var request = Resources.LoadAsync<Material>(ResourceKey);
                while (!request.isDone) yield return 0;
                template = request.asset as Material;
            }
            else
            {
                template = Resources.Load<Material>(ResourceKey);
            }
            if (!template || !template.shader || template.shader.name != ShaderName)
                throw new InvalidDataException($"Q10Water requires Resources/{ResourceKey}.mat with shader '{ShaderName}'");

            var mat = new Material(template) { name = "KTL water", enableInstancing = true };
            ConfigureMaterial(mat);
            VerifyMaterial(mat);
            ready(mat);
            if (streaming) yield return 0;
        }

        public static void ConfigureMaterial(Material mat)
        {
            if (!mat) throw new ArgumentNullException(nameof(mat));
            mat.enableInstancing = true;
            mat.SetVector("_BaseColor", BaseColorLinear);
            mat.SetVector("_ShallowColor", ShallowColorLinear);
            mat.SetVector("_BankTint", BankTintLinear);
            mat.SetVector("_BedColor", BedColorLinear);
            mat.SetFloat("_Reflect", Reflect);
            mat.SetFloat("_ReflectLow", ReflectLow);
            mat.SetFloat("_FlowSpeed", FlowSpeed);
            mat.SetFloat("_FlowCycle", FlowCycle);
            mat.SetFloat("_RippleScale", RippleScale);
            mat.SetFloat("_RippleStrength", RippleStrength);
            mat.SetFloat("_Smoothness", Smoothness);
            mat.SetFloat("_BankHorizon", BankHorizon);
            mat.SetFloat("_Extinction", Extinction);
            mat.SetFloat("_GustScale", GustScale);
            mat.SetFloat("_GustAmount", GustAmount);
        }

        public static void VerifyMaterial(Material mat)
        {
            if (!mat || !mat.shader || mat.shader.name != ShaderName)
                throw new InvalidDataException($"Invalid water shader on material '{(mat ? mat.name : "null")}'");
            if (mat.renderQueue >= 2501)
                throw new InvalidDataException($"Water material renderQueue {mat.renderQueue} must remain opaque (<2501)");
            foreach (var prop in RequiredProperties)
            {
                if (!mat.HasProperty(prop))
                    throw new InvalidDataException($"Shader '{ShaderName}' is missing required property '{prop}'");
            }
        }

        public static double DepthFromShoreM(double shoreM)
        {
            double clamped = Math.Max(0.0, shoreM);
            return Math.Min(MaxDepthM, BedDepth0M + BedSlope * clamped);
        }

        public static Color32 EncodeColor(double shoreM)
        {
            double s = Math.Max(0.0, Math.Min(ShoreRangeM, shoreM));
            double d = DepthFromShoreM(s);
            byte r = (byte)Math.Round((s / ShoreRangeM) * 255.0);
            byte g = (byte)Math.Round(Math.Max(0.0, Math.Min(1.0, d / DepthScaleM)) * 255.0);
            return new Color32(r, g, NeutralFlow, NeutralFlow);
        }

        public static void FillAttributes(List<Vector3> points, ShoreIndex shore, List<Vector2> uvs, List<Color32> colors)
        {
            uvs.Clear();
            colors.Clear();
            if (uvs.Capacity < points.Count) uvs.Capacity = points.Count;
            if (colors.Capacity < points.Count) colors.Capacity = points.Count;
            for (int i = 0; i < points.Count; i++)
            {
                var p = points[i];
                uvs.Add(new Vector2(p.x, p.z));
                double shoreM = shore != null ? shore.ShoreDistanceM(p.x, p.z) : ShoreRangeM;
                colors.Add(EncodeColor(shoreM));
            }
        }

        public static ShoreIndex BuildShoreIndex(KtlWater water)
        {
            var segments = new List<ShoreSegment>();
            CollectShoreSegments(water, segments, 0.0, 0.0);
            return segments.Count == 0 ? ShoreIndex.Empty : new ShoreIndex(segments);
        }

        // Both tiles of a seam must see the same true shores within ShoreRangeM.
        // Neighbour rings stay in the neighbour tile; CollectShoreSegments shifts them
        // into this tile's local frame. Missing neighbours leave the local index unchanged.
        public static ShoreIndex BuildShoreIndexWithNeighbors(
            KtlWater water, IReadOnlyList<(KtlWater water, int dCol, int dRow)> neighbors)
        {
            var segments = new List<ShoreSegment>();
            CollectShoreSegments(water, segments, 0.0, 0.0);
            if (neighbors != null)
            {
                for (int i = 0; i < neighbors.Count; i++)
                {
                    var n = neighbors[i];
                    CollectShoreSegments(n.water, segments, n.dCol * TileSizeM, n.dRow * TileSizeM);
                }
            }
            return segments.Count == 0 ? ShoreIndex.Empty : new ShoreIndex(segments);
        }

        public static void CollectShoreSegments(KtlWater water, List<ShoreSegment> dest, double offsetX, double offsetZ)
        {
            if (water == null || water.Empty || dest == null) return;

            // Coarse flat grid over [-1024, +1024]^2: KtlWater.Build clips identically in XZ
            // regardless of elevation or terrain tessellation, giving all true shoreline edges
            // across the full tile without false chunk-seam or tile-border shores.
            const int n = 8;
            float step = (float)(TileSizeM / n);
            var ground = new Vector3[(n + 1) * (n + 1)];
            for (int j = 0; j <= n; j++)
            {
                float z = -1024f + j * step;
                for (int i = 0; i <= n; i++)
                    ground[j * (n + 1) + i] = new Vector3(-1024f + i * step, 0f, z);
            }
            var tris = new int[n * n * 6];
            int t = 0;
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    int a = j * (n + 1) + i;
                    tris[t++] = a;
                    tris[t++] = a + (n + 1);
                    tris[t++] = a + 1;
                    tris[t++] = a + 1;
                    tris[t++] = a + (n + 1);
                    tris[t++] = a + (n + 1) + 1;
                }
            }

            var verts = new List<Vector3>();
            var idxs = new List<int>();
            water.Build(ground, tris, verts, idxs);
            CollectShoreSegmentsFromMesh(water, verts, idxs, dest, offsetX, offsetZ);
        }

        public static ShoreIndex BuildShoreIndexFromMesh(KtlWater water, List<Vector3> verts, List<int> idxs)
        {
            var segments = new List<ShoreSegment>();
            CollectShoreSegmentsFromMesh(water, verts, idxs, segments, 0.0, 0.0);
            return segments.Count == 0 ? ShoreIndex.Empty : new ShoreIndex(segments);
        }

        public static KtlWater LoadWater(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) throw new InvalidDataException("Empty KTL tile");
            var tile = new KtlReader.Tile(bytes, 2, 1, KtlCatalog.Hash(KtlCatalog.Library));
            BinaryReader cover = null;
            int faces = 0;
            for (int i = 0; i < tile.Info.SectionCount; i++)
            {
                var section = tile[i];
                if (section.Type != 3) continue;
                var raw = new byte[section.RawBytes];
                tile.Read(i, raw);
                cover = new BinaryReader(new MemoryStream(raw));
                faces = section.Count;
                break;
            }
            if (cover == null) throw new InvalidDataException("Missing KTL section 3");
            using (cover)
            {
                if (cover.ReadUInt32() != (uint)faces)
                    throw new InvalidDataException("KTL cover header");
                var water = new KtlWater();
                for (int f = 0; f < faces; f++)
                {
                    cover.ReadUInt64();
                    byte kind = cover.ReadByte();
                    cover.ReadByte();
                    cover.ReadUInt16();
                    int rings = cover.ReadInt32();
                    if (kind == 5) water.BeginFace();
                    for (int ri = 0; ri < rings; ri++)
                    {
                        int n = cover.ReadInt32();
                        int fx = cover.ReadUInt16(), fy = cover.ReadUInt16();
                        int x = fx, y = fy;
                        for (int k = 1; k <= n; k++)
                        {
                            int u = k < n ? cover.ReadUInt16() : fx;
                            int v = k < n ? cover.ReadUInt16() : fy;
                            if (kind == 5) water.Edge(x, y, u, v);
                            x = u; y = v;
                        }
                    }
                    if (kind == 5) water.EndFace();
                }
                return water;
            }
        }

        public static bool TryNeighborId(string id, int dCol, int dRow, out string neighbor)
        {
            neighbor = null;
            if (string.IsNullOrEmpty(id) || (dCol == 0 && dRow == 0)) return false;
            int dash = id.LastIndexOf('-');
            if (dash <= 0) return false;
            int dash2 = id.LastIndexOf('-', dash - 1);
            if (dash2 < 0) return false;
            if (!int.TryParse(id.Substring(dash2 + 1, dash - dash2 - 1), out int col)) return false;
            if (!int.TryParse(id.Substring(dash + 1), out int row)) return false;
            int nc = col + dCol, nr = row + dRow;
            if (nc < 0 || nr < 0 || nc > 999 || nr > 999) return false;
            neighbor = id.Substring(0, dash2 + 1) + nc.ToString("D3") + "-" + nr.ToString("D3");
            return true;
        }

        static void CollectShoreSegmentsFromMesh(
            KtlWater water, List<Vector3> verts, List<int> idxs, List<ShoreSegment> segments,
            double offsetX, double offsetZ)
        {
            if (water == null || water.Empty || idxs == null || idxs.Count == 0 || segments == null) return;

            var edgeCounts = new Dictionary<ulong, int>(idxs.Count);
            var quantized = new uint[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                var p = verts[i];
                int qx = Math.Max(0, Math.Min(MaxUnit, (int)Math.Round((p.x + TileHalfSizeM) * UnitsPerMetre)));
                int qz = Math.Max(0, Math.Min(MaxUnit, (int)Math.Round((p.z + TileHalfSizeM) * UnitsPerMetre)));
                quantized[i] = ((uint)qz << 16) | (uint)qx;
            }

            void CountEdge(uint a, uint b)
            {
                if (a == b) return;
                ulong key = a < b ? ((ulong)a << 32) | b : ((ulong)b << 32) | a;
                edgeCounts.TryGetValue(key, out int c);
                edgeCounts[key] = c + 1;
            }

            for (int k = 0; k < idxs.Count; k += 3)
            {
                uint a = quantized[idxs[k]];
                uint b = quantized[idxs[k + 1]];
                uint c = quantized[idxs[k + 2]];
                CountEdge(a, b);
                CountEdge(b, c);
                CountEdge(c, a);
            }

            foreach (var pair in edgeCounts)
            {
                if (pair.Value != 1) continue;
                uint ua = (uint)(pair.Key >> 32);
                uint ub = (uint)(pair.Key & 0xffffffffu);
                int ax = (int)(ua & 0xffffu), az = (int)(ua >> 16);
                int bx = (int)(ub & 0xffffu), bz = (int)(ub >> 16);

                // Clipping a lake/river to a tile border never creates land.
                if ((ax == bx && (ax == 0 || ax == MaxUnit)) ||
                    (az == bz && (az == 0 || az == MaxUnit)))
                    continue;

                if (!IsTrueShoreEdge(water, ax, az, bx, bz)) continue;
                var segment = new ShoreSegment(
                    ax / UnitsPerMetre - TileHalfSizeM + offsetX,
                    az / UnitsPerMetre - TileHalfSizeM + offsetZ,
                    bx / UnitsPerMetre - TileHalfSizeM + offsetX,
                    bz / UnitsPerMetre - TileHalfSizeM + offsetZ);
                if ((offsetX != 0.0 || offsetZ != 0.0) && !TouchesTileHalo(segment)) continue;
                segments.Add(segment);
            }
        }

        static bool TouchesTileHalo(ShoreSegment segment)
        {
            double halo = ShoreRangeM;
            double minX = Math.Min(segment.Ax, segment.Bx), maxX = Math.Max(segment.Ax, segment.Bx);
            double minZ = Math.Min(segment.Az, segment.Bz), maxZ = Math.Max(segment.Az, segment.Bz);
            return maxX >= -TileHalfSizeM - halo && minX <= TileHalfSizeM + halo
                && maxZ >= -TileHalfSizeM - halo && minZ <= TileHalfSizeM + halo;
        }

        static bool IsTrueShoreEdge(KtlWater water, int ax, int az, int bx, int bz)
        {
            for (int s = 0; s <= 4; s++)
            {
                double f = s * 0.25;
                double x = ax + (bx - ax) * f;
                double z = az + (bz - az) * f;
                if (water.BankFraction(x, z) > ShoreMatchFraction) return false;
            }
            return true;
        }

        public readonly struct ShoreSegment
        {
            public readonly double Ax, Az, Bx, Bz;
            public ShoreSegment(double ax, double az, double bx, double bz)
            {
                Ax = ax; Az = az; Bx = bx; Bz = bz;
            }

            public double DistanceSq(double x, double z)
            {
                double dx = Bx - Ax, dz = Bz - Az;
                double px = x - Ax, pz = z - Az;
                double lenSq = dx * dx + dz * dz;
                double t = lenSq > 1e-12 ? Math.Max(0.0, Math.Min(1.0, (px * dx + pz * dz) / lenSq)) : 0.0;
                double rx = px - t * dx, rz = pz - t * dz;
                return rx * rx + rz * rz;
            }
        }

        public sealed class ShoreIndex
        {
            public static readonly ShoreIndex Empty = new ShoreIndex(new List<ShoreSegment>(0));
            readonly Dictionary<int, List<int>> cells = new Dictionary<int, List<int>>();
            readonly List<ShoreSegment> segments;
            readonly double reachSq;

            public int SegmentCount => segments.Count;
            public double TotalLengthM
            {
                get
                {
                    double sum = 0.0;
                    for (int i = 0; i < segments.Count; i++)
                    {
                        var s = segments[i];
                        double dx = s.Bx - s.Ax, dz = s.Bz - s.Az;
                        sum += Math.Sqrt(dx * dx + dz * dz);
                    }
                    return sum;
                }
            }

            public ShoreIndex(List<ShoreSegment> segments)
            {
                this.segments = segments ?? new List<ShoreSegment>(0);
                double reach = ShoreRangeM + ShoreCellHalfDiagM;
                reachSq = reach * reach;
                for (int idx = 0; idx < this.segments.Count; idx++)
                {
                    var seg = this.segments[idx];
                    double minX = Math.Min(seg.Ax, seg.Bx) - ShoreRangeM;
                    double maxX = Math.Max(seg.Ax, seg.Bx) + ShoreRangeM;
                    double minZ = Math.Min(seg.Az, seg.Bz) - ShoreRangeM;
                    double maxZ = Math.Max(seg.Az, seg.Bz) + ShoreRangeM;
                    int x0 = Cell(minX), x1 = Cell(maxX);
                    int z0 = Cell(minZ), z1 = Cell(maxZ);
                    for (int cz = z0; cz <= z1; cz++)
                    {
                        double centerZ = -TileHalfSizeM + (cz + 0.5) * ShoreCellM;
                        for (int cx = x0; cx <= x1; cx++)
                        {
                            double centerX = -TileHalfSizeM + (cx + 0.5) * ShoreCellM;
                            if (seg.DistanceSq(centerX, centerZ) > reachSq) continue;
                            int key = cz * ShoreGridCells + cx;
                            if (!cells.TryGetValue(key, out var list))
                                cells.Add(key, list = new List<int>(4));
                            list.Add(idx);
                        }
                    }
                }
            }

            static int Cell(double local)
            {
                int c = (int)Math.Floor((local + TileHalfSizeM) / ShoreCellM);
                return c < 0 ? 0 : c >= ShoreGridCells ? ShoreGridCells - 1 : c;
            }

            public double ShoreDistanceM(double localX, double localZ)
            {
                int key = Cell(localZ) * ShoreGridCells + Cell(localX);
                if (!cells.TryGetValue(key, out var list)) return ShoreRangeM;
                double bestSq = ShoreRangeM * ShoreRangeM;
                for (int i = 0; i < list.Count; i++)
                {
                    double dSq = segments[list[i]].DistanceSq(localX, localZ);
                    if (dSq < bestSq) bestSq = dSq;
                }
                return Math.Sqrt(bestSq);
            }
        }
    }
}
