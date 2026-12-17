using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE: arrival=10 setup=2 count=4 limit=4 seconds/unit=2 grosze=150");
foreach (F? declared in new F?[] { null, F.None, F.Pallets })
foreach (int close in new[] { 30, 29 })
{
    var fit = CargoFit.Check(F.Pallets, declared);
    Console.WriteLine($"{declared?.ToString() ?? "null"} [15,{close}),[5,15) breaks [14,20),[12,16) => {fit.Status}");
}
