using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

Console.WriteLine("WORKING_VALUE mm: drzwi 850x2100, luzy L/P/D/G 20/30/40/60");
Console.WriteLine("A 1200x800x2000, B 1200x800x2001, obrot dozwolony");
foreach (var (declared, expected) in new (F?, V)[] {
    (null, V.Unknown), (F.None, V.Incompatible), (F.Pallets, V.Compatible) })
{
    var status = CargoFit.Check(F.Pallets, declared).Status;
    Console.WriteLine($"{declared?.ToString() ?? "null"}: CargoFit={status}");
    if (status != expected) throw new Exception("CargoFit");
}
