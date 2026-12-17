using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

// WORKING_VALUE. Each row is an ordered route starting with A=1 and B=4.
var routes = new[] {
    new[] { (1, "A", 2), (2, "A", -1), (2, "B", -4) },
    new[] { (1, "A", -3), (2, "A", 2) }
};
foreach (Feature? declaration in new Feature?[] { null, Feature.None, Feature.Pallets })
foreach (var route in routes)
{
    var gate = CargoFit.Check(Feature.Pallets, declaration);
    Console.Write($"WORKING_VALUE {declaration?.ToString() ?? "null"} A=1 B=4 {string.Join(" ", route)} => {gate.Status}");
    Console.WriteLine(" balance unavailable");
}
