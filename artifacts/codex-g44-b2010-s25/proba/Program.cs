using System;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE | szkody b:udar A:udar C:inne | udar wymaga foto,akt | b:foto x2 A:akt");
foreach (var declared in new CargoFit.Feature?[] { null, CargoFit.Feature.None, CargoFit.Feature.Pallets })
{
    var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
    Console.WriteLine($"{declared?.ToString() ?? "null"} -> {fit.Status} | brak cech [{string.Join(",", fit.Missing)}]");
}
