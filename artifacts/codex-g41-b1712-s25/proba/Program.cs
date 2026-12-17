using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

// WORKING_VALUE
var cases = new[] {
    new[] {(8, 15, -20)},
    new[] {(15, 20, 0), (10, 14, -10), (14, 15, 1)},
    new[] {(10, 13, 0), (14, 18, -20)},
    new[] {(19, 25, 0), (15, 19, -20)}
};
Console.WriteLine("WORKING_VALUE [10,20) s, [-20,0] x 0.1 C, 5 s");
foreach (var data in cases)
foreach (F? f in new F?[] { null, F.None, F.Refrigeration })
{
    var fit = CargoFit.Check(F.Refrigeration, f);
    Console.WriteLine($"{string.Join(" ", data)} {f?.ToString() ?? "null"} => {fit.Status}");
}
