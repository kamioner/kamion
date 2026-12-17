using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE | jedna komora, t=10 s | tolerancja=5 | 0.1 C");
foreach (F? declared in new F?[] { null, F.None, F.Refrigeration })
foreach (var input in new[] { "A=-2", "A=-2 A=3", "B=3 A=-2", "z=4 b=-2 A=-2 Z=4" })
{
    var status = CargoFit.Check(F.Refrigeration, declared).Status;
    Console.WriteLine($"{declared?.ToString() ?? "null"} | {input} | CargoFit={status}");
}
