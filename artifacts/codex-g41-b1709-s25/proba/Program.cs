using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE [10,20) band [20,80] samples [13,20)@85 [10,13)@10");
foreach (F? declared in new F?[] { null, F.None, F.Refrigeration })
    Console.WriteLine($"{declared?.ToString() ?? "null"} => {CargoFit.Check(F.Refrigeration, declared).Status}, sums unavailable");
