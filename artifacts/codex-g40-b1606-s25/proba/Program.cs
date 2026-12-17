using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

foreach (F? declared in new F?[] { null, F.None, F.Pallets })
{
    var fit = CargoFit.Check(F.Pallets, declared);
    Console.WriteLine($"WORKING_VALUE kg limit=1000 used=200 Z=800 B=10 A=20 declared={declared?.ToString() ?? "null"} before={fit.Status}");
}
