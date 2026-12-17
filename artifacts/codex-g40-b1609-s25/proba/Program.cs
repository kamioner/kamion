using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

var stack = new[] {
    (Id: "A", Kg: 80L, Limit: 100L, Stackable: true),
    (Id: "B", Kg: 60L, Limit: 50L, Stackable: false),
    (Id: "C", Kg: 50L, Limit: 0L, Stackable: false)
};
Console.WriteLine("WORKING_VALUE bottom up (ID, kg, limit kg, stackable)");
foreach (var p in stack) Console.WriteLine(p);
foreach (var d in new Feature?[] { null, Feature.None, Feature.Pallets })
    Console.WriteLine($"CargoFit {d?.ToString() ?? "null"} => {CargoFit.Check(Feature.Pallets, d).Status}");
