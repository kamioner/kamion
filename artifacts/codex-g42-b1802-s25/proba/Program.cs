using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.BulkDensityRange.Verdict;

const F bulk = F.LooseBulk;
Console.WriteLine("WORKING_VALUE kg min_g/L max_g/L capacity_L declared CargoFit -> status min_L max_L");
Check(1, 300, 600, 4, bulk, V.Certain, 2, 4);
Check(1, 300, 600, 2, bulk, V.Conditional, 2, 4);
Check(1, 300, 600, 1, bulk, V.Impossible, 2, 4);
Check(1, 600, 300, 4, bulk, V.InvalidInput);
Check(1, 300, 600, 4, null, V.Unknown);
Check(1, 300, 600, 4, F.None, V.Incompatible);
Check(1, 250, 250, 4, bulk | F.Pallets, V.Certain, 4, 4);
Check(1, 0, 600, 4, bulk, V.InvalidInput);
Check(0, 300, 600, 4, bulk, V.InvalidInput);
Check(1, 300, 600, -1, bulk, V.InvalidInput);
Check(1, 300, 600, 0, bulk, V.Impossible, 2, 4);
Check(1, 0, 0, 0, null, V.Unknown);
Check(1, 0, 0, 0, F.None, V.Incompatible);
Check(1, 300, 600, 4, bulk | (F)8, V.Unknown);
Check(long.MaxValue, 1, 1000, 4, bulk, V.Overflow);
Check(long.MaxValue, 1000, 1000, long.MaxValue, bulk, V.Certain, long.MaxValue, long.MaxValue);
Check(long.MaxValue, long.MaxValue - 1, long.MaxValue, 1000, bulk, V.Conditional, 1000, 1001);
Console.WriteLine("PASS");

void Check(long kg, long low, long high, long capacity, F? declared,
        V status, long? min = null, long? max = null)
{
    var before = CargoFit.Check(bulk, declared).Status;
    var result = BulkDensityRange.Check(kg, low, high, capacity, declared);
    Console.WriteLine($"{kg} {low} {high} {capacity} {declared?.ToString() ?? "null"} {before} -> {result}");
    if (result != (status, min, max))
        throw new Exception($"Expected {(status, min, max)}");
}
