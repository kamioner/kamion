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

        Console.WriteLine(fails == 0 ? "ALL PASS" : "FAILS " + fails);
        return fails == 0 ? 0 : 1;
    }
}
