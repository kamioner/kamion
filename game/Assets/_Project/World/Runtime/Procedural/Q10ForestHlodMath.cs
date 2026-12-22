using System;
using System.Collections.Generic;

namespace TileLab
{
    // Pure managed builder for KTL forest HLOD geometry (ADR 0015 contract, no UnityEngine calls).
    // Uses 64 m cells (32x32 grid per 2048 m tile) and 512 m chunk groups (4x4 per tile).
    // Each cell mesh has canopy + outer walls + inner cell-border walls so no gap opens when an
    // adjacent cell is still drawing individual trees. Each 512 m chunk merge omits invisible
    // interior cell-to-cell walls (saves ~50 % distant wall triangles and overdraw).
    public static class Q10ForestHlodMath
    {
        public const int SideTexels = Q10ForestMath.Side; // 1024 (2 m per texel)
        public const int CellTexels = 32;                 // 64 m
        public const int SubStepTexels = 8;               // 16 m sub-quad (4x4 per 64 m cell)
        public const int SubPerCell = CellTexels / SubStepTexels; // 4
        public const int GridSide = SideTexels / SubStepTexels;   // 128
        public const int CellsPerAxis = 32;               // 2048 / 64
        public const int CellsPerChunkAxis = 8;           // 512 / 64
        public const int ChunksPerAxis = CellsPerAxis / CellsPerChunkAxis; // 4
        public const int MinTrees = 8;                    // ADR 0015 forest_hlod.py MIN_TREES
        public const float CanopyFillThreshold = 0.25f;   // sub-quad active if >= 25 % forest

        // trees_meta.json forest_hlod.mixed & forest_hlod.py constants (WORKING_VALUE).
        public const float CanopyTileM = 48f;
        public const float EdgeTileM = 48f;
        public const float EdgeVMain = 0.75f;             // ADR 0187: omit upside-down mantle skirt
        public const float WallBottomOffsetM = -0.3f;
        public const float WallTopFrac = 0.833f;          // CHM_WALL_TOP_FRAC["mixed"]
        public const float CanopyHeightFactor = 0.80f;    // canopy sheet tucked under wall crowns
        public const float DefaultTreeHeightM = 16f;
        public const float MinWallHeightM = 6f;
        public const float MaxWallHeightM = 28f;
        public const float WallNormalUp = 0.5f;           // forest_hlod.py upward tilt

        public sealed class SubMeshData
        {
            public readonly List<float> Verts = new();    // xyz triples
            public readonly List<float> Normals = new();  // xyz triples
            public readonly List<float> Uvs = new();      // uv pairs
            public readonly List<int> CanopyTris = new();
            public readonly List<int> WallTris = new();

            public int VertexCount => Verts.Count / 3;
            public bool Empty => CanopyTris.Count == 0 && WallTris.Count == 0;
        }

        public sealed class CellEntry
        {
            public int CellIndex;
            public string Id;
            public int Trees;
            public int GroupSlot;
            public SubMeshData Data;
        }

        public sealed class GroupEntry
        {
            public int ChunkKey;
            public string Id;
            public SubMeshData Data;
        }

        public sealed class Layout
        {
            public readonly List<CellEntry> Cells = new();
            public readonly List<GroupEntry> Groups = new();
            public readonly HashSet<int> ActiveCellSet = new();
            public int TotalTreesReplaced;
            public int CanopyTris;
            public int OuterWallTris;
            public int InnerWallTris;
            public int GroupCanopyTris;
            public int GroupWallTris;
        }

        public static string CellId(int cellIndex) =>
            (cellIndex % CellsPerAxis) + "_" + (cellIndex / CellsPerAxis);

        public static int ChunkKeyOfCell(int cellIndex)
        {
            int cx = cellIndex % CellsPerAxis;
            int cz = cellIndex / CellsPerAxis;
            return (cz / CellsPerChunkAxis) * ChunksPerAxis + (cx / CellsPerChunkAxis);
        }

        public static int ClampOdd(float localM)
        {
            int v = (int)Math.Floor(localM * 0.5f) * 2 + 1;
            if (v < -1023) return -1023;
            if (v > 1023) return 1023;
            return v;
        }

        public static float WallTopHeightM(float localTreeHeightM)
        {
            float h = localTreeHeightM / WallTopFrac;
            if (h < MinWallHeightM) return MinWallHeightM;
            if (h > MaxWallHeightM) return MaxWallHeightM;
            return h;
        }

        static void AddVert(SubMeshData d, float x, float y, float z, float nx, float ny, float nz, float u, float v)
        {
            d.Verts.Add(x); d.Verts.Add(y); d.Verts.Add(z);
            d.Normals.Add(nx); d.Normals.Add(ny); d.Normals.Add(nz);
            d.Uvs.Add(u); d.Uvs.Add(v);
        }

        static void AddCanopyQuad(SubMeshData d, float x0, float z0, float x1, float z1,
            float y00, float y01, float y11, float y10)
        {
            int b = d.VertexCount;
            float inv = 1f / CanopyTileM;
            AddVert(d, x0, y00, z0, 0f, 1f, 0f, x0 * inv, z0 * inv);
            AddVert(d, x0, y01, z1, 0f, 1f, 0f, x0 * inv, z1 * inv);
            AddVert(d, x1, y11, z1, 0f, 1f, 0f, x1 * inv, z1 * inv);
            AddVert(d, x1, y10, z0, 0f, 1f, 0f, x1 * inv, z0 * inv);
            // LHS Y-up winding: (0,0,1) x (1,0,0) = (0,1,0)
            d.CanopyTris.Add(b); d.CanopyTris.Add(b + 1); d.CanopyTris.Add(b + 2);
            d.CanopyTris.Add(b); d.CanopyTris.Add(b + 2); d.CanopyTris.Add(b + 3);
        }

        static void AddWallQuad(SubMeshData d, float ax, float az, float bx, float bz,
            float ya, float yb, float wallHeightM, float nx, float nz, float uStart)
        {
            int b = d.VertexCount;
            float len = (float)Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
            float u0 = uStart / EdgeTileM;
            float u1 = (uStart + len) / EdgeTileM;
            float nLen = (float)Math.Sqrt(nx * nx + WallNormalUp * WallNormalUp + nz * nz);
            float onx = nx / nLen, ony = WallNormalUp / nLen, onz = nz / nLen;
            float ba = ya + WallBottomOffsetM;
            float bb = yb + WallBottomOffsetM;
            float ta = ya + wallHeightM;
            float tb = yb + wallHeightM;
            AddVert(d, ax, ba, az, onx, ony, onz, u0, 0f);
            AddVert(d, ax, ta, az, onx, ony, onz, u0, EdgeVMain);
            AddVert(d, bx, tb, bz, onx, ony, onz, u1, EdgeVMain);
            AddVert(d, bx, bb, bz, onx, ony, onz, u1, 0f);
            d.WallTris.Add(b); d.WallTris.Add(b + 1); d.WallTris.Add(b + 2);
            d.WallTris.Add(b); d.WallTris.Add(b + 2); d.WallTris.Add(b + 3);
        }

        // Pure managed builder. heightAt takes (localOddEastM, localOddNorthM) and returns ground Y (m).
        public static Layout BuildLayout(bool[] forestMask, int[] cellTrees, float[] cellHeightSum,
            Func<int, int, float> heightAt)
        {
            if (forestMask == null || forestMask.Length != SideTexels * SideTexels)
                throw new ArgumentException("forestMask");
            if (cellTrees == null || cellTrees.Length != CellsPerAxis * CellsPerAxis)
                throw new ArgumentException("cellTrees");
            if (cellHeightSum == null || cellHeightSum.Length != CellsPerAxis * CellsPerAxis)
                throw new ArgumentException("cellHeightSum");
            if (heightAt == null) throw new ArgumentNullException(nameof(heightAt));

            var layout = new Layout();
            var cellActive = new bool[CellsPerAxis * CellsPerAxis];
            var cellMeanH = new float[CellsPerAxis * CellsPerAxis];
            for (int c = 0; c < cellTrees.Length; c++)
            {
                if (cellTrees[c] < MinTrees) continue;
                cellActive[c] = true;
                cellMeanH[c] = cellHeightSum[c] > 0f ? cellHeightSum[c] / cellTrees[c] : DefaultTreeHeightM;
            }

            // Fill 16 m sub-quad occupancy grid only for active 64 m cells.
            var solid = new bool[GridSide * GridSide];
            int subArea = SubStepTexels * SubStepTexels;
            int minHits = (int)Math.Ceiling(subArea * CanopyFillThreshold);
            for (int cz = 0; cz < CellsPerAxis; cz++)
            for (int cx = 0; cx < CellsPerAxis; cx++)
            {
                int ci = cz * CellsPerAxis + cx;
                if (!cellActive[ci]) continue;
                for (int sz = 0; sz < SubPerCell; sz++)
                for (int sx = 0; sx < SubPerCell; sx++)
                {
                    int z0 = cz * CellTexels + sz * SubStepTexels;
                    int x0 = cx * CellTexels + sx * SubStepTexels;
                    int hits = 0;
                    for (int tz = 0; tz < SubStepTexels; tz++)
                    {
                        int row = (z0 + tz) * SideTexels + x0;
                        for (int tx = 0; tx < SubStepTexels; tx++)
                            if (forestMask[row + tx]) hits++;
                    }
                    if (hits >= minHits)
                        solid[(cz * SubPerCell + sz) * GridSide + (cx * SubPerCell + sx)] = true;
                }
            }

            float subSizeM = SubStepTexels * 2f; // 16 m
            var groupIndexByKey = new Dictionary<int, int>();

            // Directions: S (-Z), N (+Z), W (-X), E (+X)
            int[] ddx = { 0, 0, -1, 1 };
            int[] ddz = { -1, 1, 0, 0 };

            for (int cz = 0; cz < CellsPerAxis; cz++)
            for (int cx = 0; cx < CellsPerAxis; cx++)
            {
                int ci = cz * CellsPerAxis + cx;
                if (!cellActive[ci]) continue;

                var cellData = new SubMeshData();
                int chunkKey = ChunkKeyOfCell(ci);
                if (!groupIndexByKey.TryGetValue(chunkKey, out int groupSlot))
                {
                    groupSlot = layout.Groups.Count;
                    groupIndexByKey[chunkKey] = groupSlot;
                    layout.Groups.Add(new GroupEntry
                    {
                        ChunkKey = chunkKey,
                        Id = (chunkKey % ChunksPerAxis) + "_" + (chunkKey / ChunksPerAxis),
                        Data = new SubMeshData()
                    });
                }
                var groupData = layout.Groups[groupSlot].Data;
                float canopyOffset = cellMeanH[ci] * CanopyHeightFactor;
                float wallH = WallTopHeightM(cellMeanH[ci]);

                for (int sz = 0; sz < SubPerCell; sz++)
                for (int sx = 0; sx < SubPerCell; sx++)
                {
                    int gx = cx * SubPerCell + sx;
                    int gz = cz * SubPerCell + sz;
                    if (!solid[gz * GridSide + gx]) continue;

                    float x0 = -1024f + gx * subSizeM;
                    float z0 = -1024f + gz * subSizeM;
                    float x1 = x0 + subSizeM;
                    float z1 = z0 + subSizeM;
                    float h00 = heightAt(ClampOdd(x0), ClampOdd(z0));
                    float h01 = heightAt(ClampOdd(x0), ClampOdd(z1));
                    float h11 = heightAt(ClampOdd(x1), ClampOdd(z1));
                    float h10 = heightAt(ClampOdd(x1), ClampOdd(z0));

                    AddCanopyQuad(cellData, x0, z0, x1, z1,
                        h00 + canopyOffset, h01 + canopyOffset, h11 + canopyOffset, h10 + canopyOffset);
                    AddCanopyQuad(groupData, x0, z0, x1, z1,
                        h00 + canopyOffset, h01 + canopyOffset, h11 + canopyOffset, h10 + canopyOffset);
                    layout.CanopyTris += 2;
                    layout.GroupCanopyTris += 2;

                    for (int dir = 0; dir < 4; dir++)
                    {
                        int ngx = gx + ddx[dir];
                        int ngz = gz + ddz[dir];
                        bool outOfTile = (uint)ngx >= GridSide || (uint)ngz >= GridSide;
                        bool neighborSolid = !outOfTile && solid[ngz * GridSide + ngx];
                        int ncx = outOfTile ? -1 : ngx / SubPerCell;
                        int ncz = outOfTile ? -1 : ngz / SubPerCell;
                        bool sameCell = ncx == cx && ncz == cz;
                        if (sameCell && neighborSolid) continue;

                        bool sameChunk = !outOfTile && (ncx / CellsPerChunkAxis == cx / CellsPerChunkAxis) &&
                                         (ncz / CellsPerChunkAxis == cz / CellsPerChunkAxis);
                        bool innerCellWall = !outOfTile && !sameCell && neighborSolid;
                        // Keep outer + cell-border walls in per-cell mesh (closes seam when neighbor draws trees).
                        // Omit invisible interior cell-to-cell walls inside the merged 512 m chunk mesh.
                        bool addToGroup = !neighborSolid || !sameChunk;

                        float ax, az, bx, bz, ya, yb, nx, nz, uStart;
                        switch (dir)
                        {
                            case 0: // South (-Z)
                                ax = x0; az = z0; bx = x1; bz = z0; ya = h00; yb = h10; nx = 0f; nz = -1f; uStart = ax + 1024f; break;
                            case 1: // North (+Z)
                                ax = x1; az = z1; bx = x0; bz = z1; ya = h11; yb = h01; nx = 0f; nz = 1f; uStart = bx + 1024f; break;
                            case 2: // West (-X)
                                ax = x0; az = z1; bx = x0; bz = z0; ya = h01; yb = h00; nx = -1f; nz = 0f; uStart = bz + 1024f; break;
                            default: // East (+X)
                                ax = x1; az = z0; bx = x1; bz = z1; ya = h10; yb = h11; nx = 1f; nz = 0f; uStart = az + 1024f; break;
                        }
                        AddWallQuad(cellData, ax, az, bx, bz, ya, yb, wallH, nx, nz, uStart);
                        if (innerCellWall) layout.InnerWallTris += 2;
                        else layout.OuterWallTris += 2;

                        if (addToGroup)
                        {
                            AddWallQuad(groupData, ax, az, bx, bz, ya, yb, wallH, nx, nz, uStart);
                            layout.GroupWallTris += 2;
                        }
                    }
                }

                if (cellData.Empty) continue;
                layout.ActiveCellSet.Add(ci);
                layout.TotalTreesReplaced += cellTrees[ci];
                layout.Cells.Add(new CellEntry
                {
                    CellIndex = ci,
                    Id = CellId(ci),
                    Trees = cellTrees[ci],
                    GroupSlot = groupSlot,
                    Data = cellData
                });
            }

            // Drop empty groups if any cell had zero solid sub-quads and remap indices.
            var remap = new int[layout.Groups.Count];
            var kept = new List<GroupEntry>();
            for (int i = 0; i < layout.Groups.Count; i++)
            {
                if (layout.Groups[i].Data.Empty) { remap[i] = -1; continue; }
                remap[i] = kept.Count;
                kept.Add(layout.Groups[i]);
            }
            if (kept.Count != layout.Groups.Count)
            {
                layout.Groups.Clear();
                layout.Groups.AddRange(kept);
                foreach (var c in layout.Cells) c.GroupSlot = remap[c.GroupSlot];
            }
            return layout;
        }
    }
}
