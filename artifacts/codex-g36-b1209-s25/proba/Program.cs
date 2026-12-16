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
}
