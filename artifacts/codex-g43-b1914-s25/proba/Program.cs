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
