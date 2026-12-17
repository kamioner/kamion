using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

Console.WriteLine("WORKING_VALUE mm, rzędy x kolumny");
Check(F.Pallets, 2400, 2400, 800, 1200, true, V.Compatible, 2, 3, 6, false);
Check(F.Pallets, 2400, 2399, 800, 1200, true, V.Compatible, 2, 2, 4, true);
Check(F.Pallets, 2400, 2399, 800, 1200, false, V.Compatible, 1, 3, 3, false);
Check(null, 2400, 2400, 800, 1200, true, V.Unknown);
Check(F.None, 2400, 2400, 800, 1200, true, V.Incompatible);
Check((F)8, 0, 0, 0, 0, true, V.Unknown);
Check(F.None, 0, 0, 0, 0, true, V.Incompatible);
Check(F.Pallets | F.Refrigeration, 1, 1, 2, 3, true, V.Compatible);
Check(F.Pallets, int.MaxValue, int.MaxValue, 1, 1, true, V.Compatible,
    int.MaxValue, int.MaxValue, 4611686014132420609L, false);
foreach (var (w,h,p,q) in new[]{(0,1,1,1),(1,-1,1,1),(1,1,0,1),(1,1,1,-1)})
{
    try { PalletRowCapacity.Calculate(F.Pallets,w,h,p,q,true); }
    catch (ArgumentOutOfRangeException) { Console.WriteLine($"PASS invalid {w} {h} {p} {q}"); continue; }
    throw new Exception("Invalid dimensions accepted");
}

static void Check(F? f, int w, int h, int p, int q, bool allow, V expected,
    int rows=0, int columns=0, long count=0, bool rotated=false)
{
    var (status, grid) = PalletRowCapacity.Calculate(f,w,h,p,q,allow);
    if (status != expected || grid.HasValue != (expected == V.Compatible))
        throw new Exception($"Unexpected {status} or layout presence");
    string result = "-";
    if (grid is PalletRowCapacity.Layout g)
    {
        result = $"{g.Rows}x{g.Columns}={g.Count} rotated={g.Rotated}";
        if ((g.Rows,g.Columns,g.Count,g.Rotated) != (rows,columns,count,rotated))
            throw new Exception(result);
    }
    Console.WriteLine($"PASS {f?.ToString() ?? "null"} {w}x{h} {p}x{q} allow={allow} {status} {result}");
}
