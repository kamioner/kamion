using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

var manifest = new[] { ("D","P3","L2"), ("C","P2","L1"), ("B","P1","L2"), ("A","P1","L1") };
var declarations = new Feature?[] { null, Feature.None, Feature.Pallets };
Console.WriteLine("WORKING_VALUE " + string.Join(", ", manifest));
Console.WriteLine("Carton A scan, Pallet P1 seal, Lot L1 quality, Pallet p1 foreign");
foreach (var d in declarations)
    Console.WriteLine($"CargoFit {d?.ToString() ?? "null"} -> {Check(Feature.Pallets,d).Status}");
