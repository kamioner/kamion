using System;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE | empty, loaded, unresolved (km)");
Check(2, 6, 2, 20, 40);
Check(0, 0, 0, null, null);
Check(2, 6, 0, 25, 25);
Check(0, 0, 2, 0, 100);
Check(0, 6, 0, 0, 0);
Check(2, 0, 0, 100, 100);

static void Check(double empty, double loaded, double unknown, double? lower, double? upper)
{
    var m = new EmptyMileage();
    m.Record(0, false);
    m.Record(empty, true);
    m.Record(empty + loaded, true);
    m.Record(empty + loaded + unknown, false, true);
    Console.WriteLine($"IN {empty},{loaded},{unknown} | EmptyMileage {m.EmptyKm},{m.LoadedKm},{m.UnresolvedKm}");
    if ((m.EmptyKm, m.LoadedKm, m.UnresolvedKm) != (empty, loaded, unknown))
        throw new Exception("Mileage mismatch");
    var result = EmptyShareBounds.Calculate(m);
    if (result?.LowerPercent != lower || result?.UpperPercent != upper)
        throw new Exception("Bounds mismatch");
    if ((m.EmptyKm, m.LoadedKm, m.UnresolvedKm) != (empty, loaded, unknown))
        throw new Exception("Mileage changed");
    Console.WriteLine(result.HasValue
        ? $"PASS {result.Value.LowerPercent}%..{result.Value.UpperPercent}%"
        : "PASS null");
    if (!result.HasValue)
    {
        var rollback = new EmptyMileage();
        rollback.Record(2, false);
        rollback.Record(0, true);
        if (EmptyShareBounds.Calculate(rollback).HasValue) throw new Exception("Rollback");
        Console.WriteLine("PASS rollback 2 -> 0: null");
    }
}
