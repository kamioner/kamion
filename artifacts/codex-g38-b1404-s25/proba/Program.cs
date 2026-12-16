using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit.Feature;
using F = Game.Gameplay.CargoFit.Feature;

F?[] batches = { Refrigeration, Refrigeration, null };
Console.WriteLine("WORKING_VALUE declared=None");
for (int i = 0; i < batches.Length; i++)
{
    var row = CargoFit.Check(batches[i], None);
    Console.WriteLine($"{i} {batches[i]?.ToString() ?? "null"} => {row.Status} [{string.Join(",", row.Missing)}]");
}
