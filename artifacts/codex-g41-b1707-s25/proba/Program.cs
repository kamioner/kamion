using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

Console.WriteLine("WORKING_VALUE [10,40) s, validity 5 s, temperature -15 x 0.1 C");
foreach (Feature? declared in new Feature?[] { null, Feature.None, Feature.Refrigeration })
foreach (int[] times in new[] { new[] { 30, 8, 12, 17, 12, 40 }, Array.Empty<int>(), new[] { 10, 15, 20, 25, 30, 35 }, new[] { 5, 39 } })
{
    var status = Check(Feature.Refrigeration, declared).Status;
    Console.WriteLine($"{declared?.ToString() ?? "null"} [{string.Join(",", times)}] => {status}");
}
