using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using S = Game.Gameplay.ReceiptWeightDrift.Status;

Console.WriteLine("WORKING_VALUE | declared | dispatch | receipt | tolerance (g) | outcome and nets, delta");
Check(null, 1200, 200, 1250, 300, 49, S.Unknown);
Check(F.None, 1200, 200, 1250, 300, 49, S.Incompatible);
Check(F.Pallets, 1200, 200, 1250, 300, 49, S.Reweigh, 1000, 950, -50);
Check(F.Pallets, 1200, 200, 1250, 300, 50, S.WithinTolerance, 1000, 950, -50);
Check(F.Pallets, 1200, 200, 1351, 300, 50, S.Reweigh, 1000, 1051, 51);
Check(F.Pallets, 1200, 200, 299, 300, 50, S.InvalidInput);
Check(F.Pallets, 1, 2, 3, 0, 0, S.InvalidInput);
Check(F.Pallets, 1, -1, 3, 0, 0, S.InvalidInput);
Check(F.Pallets, 1, 0, 3, long.MinValue, 0, S.InvalidInput);
Check(F.Pallets, 1, 0, 3, 0, -1, S.InvalidInput);
Check(F.Pallets, long.MinValue, 1, 3, 0, 0, S.InvalidInput);
Check(F.Pallets, long.MaxValue, 0, 0, 0, long.MaxValue, S.WithinTolerance, long.MaxValue, 0, -long.MaxValue);
Check(F.Pallets, 0, 0, long.MaxValue, 0, 0, S.Reweigh, 0, long.MaxValue, long.MaxValue);
Check(F.Pallets | F.Refrigeration, 4, 2, 3, 1, 0, S.WithinTolerance, 2, 2, 0);
Check((F)8, 0, 0, 0, 0, 0, S.Unknown);
Check(null, -1, 0, 0, 0, -1, S.Unknown);
Check(F.None, -1, 0, 0, 0, -1, S.Incompatible);
Console.WriteLine("PASS 17/17");

static void Check(F? declared, long grossOut, long tareOut, long grossIn, long tareIn,
    long tolerance, S expected, long? sent = null, long? received = null, long? difference = null)
{
    var result = ReceiptWeightDrift.Check(declared, grossOut, tareOut, grossIn, tareIn, tolerance);
    Console.WriteLine($"{declared?.ToString() ?? "null"} | {grossOut}/{tareOut} | {grossIn}/{tareIn} | {tolerance} | {result}");
    if (result != (expected, sent, received, difference))
        throw new Exception($"Expected {(expected, sent, received, difference)}, got {result}");
}
