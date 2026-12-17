using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

// WORKING_VALUE
foreach (F? declared in new F?[] { null, F.None, F.LooseBulk })
foreach (var (kg, b, a) in new[] { (1,1,1), (7,0,0), (5,4,3), (9,4,3) })
{
    var status = CargoFit.Check(F.LooseBulk, declared).Status;
    Console.WriteLine($"{declared?.ToString() ?? "null"} kg={kg} b={b} A={a}: {status}");
}
