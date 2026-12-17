using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

Console.WriteLine("WORKING_VALUE mm: interior=2100 clearance=100 spacer=20 A=2000 B=1000+990");
foreach (Feature? declaration in new Feature?[] { null, Feature.None, Feature.Pallets })
{
    var status = Check(Feature.Pallets, declaration).Status;
    Console.WriteLine($"CargoFit {declaration?.ToString() ?? "null"}: {status}, no stack measurements");
}
