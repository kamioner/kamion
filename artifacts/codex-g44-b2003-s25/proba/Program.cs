using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

Console.WriteLine("WORKING_VALUE plan [10,20], odbior [15,19] [8,12] [12,14] [22,23]");
foreach (var declared in new Feature?[] { null, Feature.None, Feature.Pallets })
{
    var fit = Check(Feature.Pallets, declared);
    Console.WriteLine($"{declared?.ToString() ?? "null"}: {fit.Status}, brak cech [{string.Join(",", fit.Missing)}]");
}
