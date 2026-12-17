using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using static Game.Gameplay.CrateDetourValue;

Console.WriteLine("WORKING_VALUE declared refund_gr fee_gr ml gr_per_l fit fuel_gr minimum_gr net_gr");
foreach (F? declared in new F?[] { null, F.None, F.Pallets })
foreach (long refund in new long[] { 102, 101, 100 })
{
    var r = Evaluate(declared, refund, 100, 1, 500);
    var expected = declared == null ? V.Unknown : declared == F.None ? V.Incompatible : V.Compatible;
    bool ok = expected == V.Compatible;
    if (r.Status != expected || r.FuelCostGr != (ok ? 1L : (long?)null) ||
        r.MinimumRefundGr != (ok ? 101L : (long?)null) || r.NetGr != (ok ? refund - 101 : (long?)null))
        throw new Exception("Quote mismatch");
    Console.WriteLine($"{declared?.ToString() ?? "null"} {refund} 100 1 500 {r.Status} {r.FuelCostGr?.ToString() ?? "-"} {r.MinimumRefundGr?.ToString() ?? "-"} {r.NetGr?.ToString() ?? "-"}");
}

void Throws<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception(typeof(T).Name);
}
if (Evaluate(F.Pallets | F.Refrigeration, 0, 0, 1, 499).NetGr != 0 ||
    Evaluate(F.Pallets, 0, 0, 3, 500).NetGr != -2 ||
    Evaluate(F.Pallets, 0, 0, long.MaxValue, 1000).NetGr != -long.MaxValue ||
    Evaluate((F)9, -1, 0, 0, 0).Status != V.Unknown)
    throw new Exception("Boundary");
Throws<ArgumentOutOfRangeException>(() => Evaluate(F.Pallets, -1, 0, 0, 0));
Throws<ArgumentOutOfRangeException>(() => Evaluate(F.Pallets, 0, -1, 0, 0));
Throws<ArgumentOutOfRangeException>(() => Evaluate(F.Pallets, 0, 0, -1, 0));
Throws<ArgumentOutOfRangeException>(() => Evaluate(F.Pallets, 0, 0, 0, -1));
Throws<OverflowException>(() => Evaluate(F.Pallets, 0, long.MaxValue, 1, 500));
Throws<OverflowException>(() => Evaluate(F.Pallets, 0, 0, long.MaxValue, 1001));
Throws<OverflowException>(() => Evaluate(F.Pallets, 0, 0, long.MaxValue, long.MaxValue));
Console.WriteLine("PASS 9 quotes + 4 boundaries + 4 invalid inputs + 3 overflows");
