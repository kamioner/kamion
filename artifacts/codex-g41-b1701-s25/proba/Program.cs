using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

// WORKING_VALUE, temperatury w 0,1 °C
foreach (F? declared in new F?[] { null, F.None, F.Refrigeration })
foreach (var (min, max) in new[] { (20, 40), (21, 40), (40, 21) })
{
    var fit = CargoFit.Check(F.Refrigeration, declared);
    Console.WriteLine($"{declared?.ToString() ?? "null"} A[-10,20] B[{min},{max}] {fit.Status}");
}
