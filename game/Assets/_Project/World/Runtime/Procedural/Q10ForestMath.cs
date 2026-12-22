using System;

namespace TileLab
{
    // Deterministic forest-edge rules for Q10-06. Distances in metres.
    // WORKING_VALUE: helium-las-woda-parametry-s25 edge density 0.66 / 0.76 and
    // roadside height 0.45-0.75 of interior. Interior spacing stays the Visit 4.5 m grid.
    public static class Q10ForestMath
    {
        public const int Side = 1024;
        public const int EdgeNearM = 6;
        public const int EdgeFarM = 12;
        public const int RoadTuftM = 16;
        // Visit spacing is 4.5 m. Fill 3 texels (6 m) so interior gaps are not edges.
        public const int SpacingM = 6;
        public const int SpacingTexels = 3;
        public const float InteriorEmbedM = 0.15f;
        public const float SlopeEmbedM = 0.25f;
        public const float SlopeThreshold = 0.10f;

        // verge_tufts.png layout (tools/worldgen/streetscape/verge_atlas.py):
        //   v 0.00..0.25 = V_SHORT (8 cells, herbs <= 0.4 m)
        //   v 0.25..0.50 = V_TALL  (8 cells, tall plants <= 1.1 m; cell 6 = mugwort bush)
        //   v 0.50..1.00 = V_MAIZE (4 cells, fodder maize — NEVER use as forest shrubs)
        public const float ShrubWidthM = 1.6f;
        public const float ShrubHeightM = 1.35f;
        public const float ShrubMaxScale = 1.24f;
        public const float ShrubV0 = 0.25f, ShrubV1 = 0.50f;
        public const int ShrubCols = 8, ShrubCol = 6;
        public const float ShrubRoadPadM = 1.1f;

        public const float TuftWidthM = 1.1f;
        public const float TuftHeightM = 0.48f;
        public const float TuftMaxScale = 1.19f;
        public const float TuftV0 = 0.00f, TuftV1 = 0.25f;
        public const int TuftCols = 8, TuftCol = 0;
        public const float TuftRoadPadM = 0.7f;

        // Shorter cull ranges than trees (tree_* = 600 m mobile / 600-1500 m PC + HLOD horizon).
        // WORKING_VALUE: keep Q10-06 undergrowth cards inside the near/individual-tree zone.
        public const float TreeRefCullM = 600f;
        public const float ShrubCullM = 120f;
        public const float TuftCullM = 55f;
        public const float BarkCullM = 55f;

        public static uint Mix(uint h)
        {
            unchecked
            {
                h = (h ^ (h >> 16)) * 0x7feb352d;
                h = (h ^ (h >> 15)) * 0x846ca68b;
                return h ^ (h >> 16);
            }
        }

        public static uint Hash(int absEastTexel, int absNorthTexel, int salt)
        {
            return Mix(unchecked((uint)absEastTexel * 0x9e3779b9u ^ (uint)absNorthTexel * 0x85ebca6bu ^ (uint)salt * 0xc2b2ae35u));
        }

        public static int Texel(int localOddM) => (localOddM + 1023) / 2;

        public static int LocalOdd(int texel) => texel * 2 - 1023;

        // Occupied texels are Visit trees that survived water exclusion.
        // A missing neighbour inside the tile is a real gap (edge, road or water).
        // A search that only leaves the tile is treated as continuing forest so
        // seams do not grow a second belt of shrubs.
        // Expand Visit trees by SpacingTexels so a 4.5 m interior lattice becomes a
        // continuous body. Out-of-tile cells stay empty and do not invent a seam edge.
        public static void FillSpacing(bool[] occupied)
        {
            if (occupied == null || occupied.Length != Side * Side) throw new ArgumentException("occupied");
            var src = (bool[])occupied.Clone();
            int r = SpacingTexels;
            for (int z = 0; z < Side; z++)
            for (int x = 0; x < Side; x++)
            {
                if (src[z * Side + x]) { occupied[z * Side + x] = true; continue; }
                bool hit = false;
                for (int dz = -r; dz <= r && !hit; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int xx = x + dx, zz = z + dz;
                    if ((uint)xx >= Side || (uint)zz >= Side) continue;
                    if (src[zz * Side + xx]) { hit = true; break; }
                }
                occupied[z * Side + x] = hit;
            }
        }

        public static int MarginM(bool[] filled, int tx, int tz)
        {
            int raw = EdgeDistanceM(filled, tx, tz);
            if (raw > EdgeFarM + SpacingM) return raw;
            return Math.Max(0, raw - SpacingM);
        }

        // Chebyshev distance (m) to nearest road texel, capped at EdgeFarM + SpacingM + 2.
        // Prevents FillSpacing(r=3) from bridging narrow forest roads into fake deep interior.
        public static int RoadEdgeM(bool[] road, int tx, int tz)
        {
            if (road == null || road.Length != Side * Side) throw new ArgumentException("road");
            int best = EdgeFarM + SpacingM + 2;
            if ((uint)tx >= Side || (uint)tz >= Side) return best;
            if (road[tz * Side + tx]) return 0;
            int maxR = EdgeFarM / 2;
            for (int r = 1; r <= maxR; r++)
            {
                for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Abs(dx) != r && Math.Abs(dz) != r) continue;
                    int x = tx + dx, z = tz + dz;
                    if ((uint)x >= Side || (uint)z >= Side) continue;
                    if (road[z * Side + x]) return r * 2;
                }
            }
            return best;
        }

        public static int MarginWithRoadM(bool[] filled, bool[] road, int tx, int tz) =>
            Math.Min(MarginM(filled, tx, tz), RoadEdgeM(road, tx, tz));

        // Symmetric odd-metre jitter {-2, 0, +2} so texel centres never pick up a +1 m bias.
        public static int JitterOdd(int baseOddM, uint hash, int shift) =>
            Math.Clamp(baseOddM + (((int)((hash >> shift) % 3)) - 1) * 2, -1023, 1023);

        public static int LayerKey(int localOddX, int localOddZ) =>
            ((localOddZ + 1024) << 12) | ((localOddX + 1024) & 0xFFF);

        public static bool IsPineName(string name) =>
            name != null && name.StartsWith("tree_pine_", StringComparison.Ordinal);

        public static int EdgeDistanceM(bool[] occupied, int tx, int tz)
        {
            if (occupied == null || occupied.Length != Side * Side) throw new ArgumentException("occupied");
            if ((uint)tx >= Side || (uint)tz >= Side) return EdgeFarM + SpacingM + 2;
            int best = EdgeFarM + SpacingM + 2;
            int maxR = (EdgeFarM + SpacingM) / 2;
            for (int r = 1; r <= maxR; r++)
            {
                for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Abs(dx) != r && Math.Abs(dz) != r) continue;
                    int x = tx + dx, z = tz + dz;
                    if ((uint)x >= Side || (uint)z >= Side) continue;
                    if (!occupied[z * Side + x])
                    {
                        int dist = Math.Max(Math.Abs(dx), Math.Abs(dz)) * 2;
                        if (dist < best) best = dist;
                    }
                }
                if (best <= r * 2) return best;
            }
            return best;
        }

        public static bool KeepCanopy(int edgeM, uint hash)
        {
            if (edgeM > EdgeFarM) return true;
            int keep = edgeM <= EdgeNearM ? 66 : 76;
            return hash % 100 < keep;
        }

        public static float HeightScale(int edgeM, uint hash)
        {
            if (edgeM > EdgeFarM) return 1f;
            float u = (hash >> 8) % 1000 / 1000f;
            if (edgeM <= EdgeNearM) return 0.45f + 0.30f * u;
            return 0.75f + 0.20f * u;
        }

        public static float EmbedM(float slope)
        {
            float extra = slope > SlopeThreshold ? SlopeEmbedM - InteriorEmbedM : 0f;
            extra += Math.Min(0.10f, Math.Max(0f, slope) * 0.40f);
            return InteriorEmbedM + extra;
        }

        public static bool WantShrub(int edgeM, uint hash) => edgeM <= EdgeNearM && hash % 5 != 0;

        public static bool WantTuft(int edgeM, bool nearRoad, uint hash) =>
            (edgeM <= EdgeFarM || nearRoad) && hash % 3 != 0;

        public static bool WantBark(int edgeM, bool nearRoad) => edgeM <= EdgeFarM || nearRoad;

        public static string Id(int absEastCm, int absNorthCm, string layer) =>
            absEastCm.ToString() + ":" + absNorthCm.ToString() + ":" + layer;

        public static int AbsCm(int tileOriginM, int localM) => (tileOriginM + localM) * 100;
    }
}
