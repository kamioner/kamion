using System;
using TileLab;

static class Q10ForestOffline
{
    static int fails;

    static void Check(bool ok, string name)
    {
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
        if (!ok) fails++;
    }

    static int Main()
    {
        var occupied = new bool[Q10ForestMath.Side * Q10ForestMath.Side];
        // Interior block 20x20 texels, plus a road-like gap on the west.
        for (int z = 40; z < 60; z++)
        for (int x = 40; x < 60; x++)
            occupied[z * Q10ForestMath.Side + x] = true;
        for (int z = 40; z < 60; z++)
            occupied[z * Q10ForestMath.Side + 40] = false;

        int interior = Q10ForestMath.EdgeDistanceM(occupied, 50, 50);
        int edge = Q10ForestMath.EdgeDistanceM(occupied, 41, 50);
        Check(interior > Q10ForestMath.EdgeFarM, "interior stays beyond 12 m");
        Check(edge <= Q10ForestMath.EdgeNearM, "gap neighbour is near edge");

        // Visit lattice ~4.5 m: raw empty texels must not turn the interior into an edge.
        var lattice = new bool[Q10ForestMath.Side * Q10ForestMath.Side];
        for (int z = 40; z <= 70; z += 3)
        for (int x = 40; x <= 70; x += 3)
            lattice[z * Q10ForestMath.Side + x] = true;
        int rawLattice = Q10ForestMath.EdgeDistanceM(lattice, 55, 55);
        Check(rawLattice <= Q10ForestMath.EdgeNearM, "raw lattice looks like a false edge, got " + rawLattice);
        Q10ForestMath.FillSpacing(lattice);
        int filledInterior = Q10ForestMath.MarginM(lattice, 55, 55);
        int filledEdge = Q10ForestMath.MarginM(lattice, 40, 55);
        Check(filledInterior > Q10ForestMath.EdgeFarM, "filled lattice interior stays beyond 12 m, got " + filledInterior);
        Check(filledEdge <= Q10ForestMath.EdgeFarM, "filled lattice rim is a margin, got " + filledEdge);

        // Tile-border tree whose only missing neighbours lie outside the tile.
        var border = new bool[Q10ForestMath.Side * Q10ForestMath.Side];
        for (int z = 0; z < 20; z++)
        for (int x = 0; x < 20; x++)
            border[z * Q10ForestMath.Side + x] = true;
        int borderDist = Q10ForestMath.EdgeDistanceM(border, 0, 10);
        Check(borderDist > Q10ForestMath.EdgeFarM, "tile seam is not a fake forest edge");
        Q10ForestMath.FillSpacing(border);
        int borderMargin = Q10ForestMath.MarginM(border, 0, 10);
        Check(borderMargin > Q10ForestMath.EdgeFarM, "filled tile seam is not a fake forest edge, got " + borderMargin);

        uint h = Q10ForestMath.Hash(12, 34, 1);
        Check(h == Q10ForestMath.Hash(12, 34, 1), "hash is deterministic");
        Check(Q10ForestMath.KeepCanopy(20, 0), "interior canopy kept");
        int kept = 0;
        for (int i = 0; i < 1000; i++)
            if (Q10ForestMath.KeepCanopy(4, Q10ForestMath.Hash(i, 7, 1))) kept++;
        Check(kept > 600 && kept < 720, "near-edge keep rate near 66 percent, got " + kept);

        Check(Q10ForestMath.HeightScale(20, 1) == 1f, "interior height unchanged");
        float low = Q10ForestMath.HeightScale(3, 0);
        Check(low >= 0.45f && low <= 0.75f, "near-edge height 0.45-0.75");
        Check(Q10ForestMath.EmbedM(0.02f) >= 0.15f && Q10ForestMath.EmbedM(0.02f) < 0.20f, "flat embed near 0.15");
        Check(Q10ForestMath.EmbedM(0.20f) >= 0.25f, "steep embed at least 0.25");

        var ids = new System.Collections.Generic.HashSet<string>();
        Check(ids.Add(Q10ForestMath.Id(100, 200, "canopy")), "id insert");
        Check(!ids.Add(Q10ForestMath.Id(100, 200, "canopy")), "duplicate id rejected");
        Check(ids.Add(Q10ForestMath.Id(100, 200, "tuft")), "layer separates ids");

        Check(Q10ForestMath.WantShrub(4, 1), "near edge can host shrub");
        Check(!Q10ForestMath.WantShrub(20, 1), "interior has no shrub belt");
        Check(Q10ForestMath.WantTuft(20, true, 1), "roadside interior gets tuft");
        Check(!Q10ForestMath.WantBark(20, false), "deep interior skips bark collar");

        // Regression tests from helium-przeglad-las-s25 review:
        // 1. Atlas UV rows never enter V_MAIZE (0.50..1.00).
        Check(Q10ForestMath.ShrubV0 >= 0.25f && Q10ForestMath.ShrubV1 <= 0.50f, "shrub stays in V_TALL, not maize");
        Check(Q10ForestMath.TuftV0 >= 0.00f && Q10ForestMath.TuftV1 <= 0.25f, "tuft stays in V_SHORT single row");
        // 2. Road padding covers full scaled card half-width.
        Check(Q10ForestMath.ShrubRoadPadM > Q10ForestMath.ShrubWidthM * Q10ForestMath.ShrubMaxScale * 0.5f,
            "shrub road pad covers scaled card half-width");
        Check(Q10ForestMath.TuftRoadPadM > Q10ForestMath.TuftWidthM * Q10ForestMath.TuftMaxScale * 0.5f,
            "tuft road pad covers scaled card half-width");
        // 3. Narrow forest road is not bridged by FillSpacing(r=3).
        var forestWithRoad = new bool[Q10ForestMath.Side * Q10ForestMath.Side];
        var roadMask = new bool[Q10ForestMath.Side * Q10ForestMath.Side];
        for (int z = 100; z < 160; z++)
        for (int x = 100; x < 160; x++)
        {
            if (x >= 129 && x <= 131) roadMask[z * Q10ForestMath.Side + x] = true; // 6 m wide forest track
            else if (x % 2 == 0 && z % 2 == 0) forestWithRoad[z * Q10ForestMath.Side + x] = true;
        }
        Q10ForestMath.FillSpacing(forestWithRoad);
        int bridgedOnly = Q10ForestMath.MarginM(forestWithRoad, 128, 130);
        int withRoad = Q10ForestMath.MarginWithRoadM(forestWithRoad, roadMask, 128, 130);
        int farFromRoad = Q10ForestMath.MarginWithRoadM(forestWithRoad, roadMask, 148, 130);
        Check(bridgedOnly > Q10ForestMath.EdgeFarM, "FillSpacing alone bridges narrow forest road, got " + bridgedOnly);
        Check(withRoad <= Q10ForestMath.EdgeNearM, "MarginWithRoadM keeps narrow forest road as near edge, got " + withRoad);
        Check(farFromRoad > Q10ForestMath.EdgeFarM, "interior far from road stays deep interior, got " + farFromRoad);
        // 4. Symmetric odd jitter and layer key deduplication.
        int cNeg = 0, cZero = 0, cPos = 0;
        bool allOdd = true;
        for (int i = 0; i < 900; i++)
        {
            int j = Q10ForestMath.JitterOdd(11, Q10ForestMath.Hash(i, 3, 2), 0);
            if ((j & 1) == 0) allOdd = false;
            if (j == 9) cNeg++; else if (j == 11) cZero++; else if (j == 13) cPos++;
        }
        Check(allOdd, "jitter stays odd");
        Check(cNeg > 200 && cZero > 200 && cPos > 200, "jitter is symmetric around base");
        var seen = new System.Collections.Generic.HashSet<int>();
        Check(seen.Add(Q10ForestMath.LayerKey(-1023, 1023)), "layer key min/max");
        Check(!seen.Add(Q10ForestMath.LayerKey(-1023, 1023)), "layer key rejects duplicate");
        Check(seen.Add(Q10ForestMath.LayerKey(1023, -1023)), "layer key distinguishes swapped coords");
        // 5. Pine bark collar restricted to pine species.
        Check(Q10ForestMath.IsPineName("tree_pine_0"), "pine_0 accepted");
        Check(!Q10ForestMath.IsPineName("tree_birch_0"), "birch_0 rejected for pine collar");
        Check(!Q10ForestMath.IsPineName("tree_spruce_2"), "spruce_2 rejected for pine collar");

        Console.WriteLine(fails == 0 ? "ALL PASS" : "FAILS " + fails);
        return fails == 0 ? 0 : 1;
    }
}
