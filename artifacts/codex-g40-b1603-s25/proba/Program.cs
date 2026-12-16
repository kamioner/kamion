using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

Console.WriteLine("WORKING_VALUE mm floor=100x200 (id,x,y,w,d)");
var inputs = new[] { ("A",-3,-7,40,60), ("B",60,140,40,60), ("C",60,140,60,40), ("D",80,190,40,60) };
foreach (var row in inputs) Console.WriteLine(row);
foreach (var f in new Feature?[] { null, Feature.None, Feature.Pallets })
{
    var status = Check(Feature.Pallets, f).Status;
    Console.WriteLine($"{f?.ToString() ?? "null"} before={status}");
}
