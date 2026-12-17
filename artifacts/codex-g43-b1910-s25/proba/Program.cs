using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE: issued A=1+1+1, returned A=1,a=1, empty/full A=1/2 or missing");
foreach (F? f in new F?[] { null, F.None, F.Pallets })
{
    var fit = CargoFit.Check(F.Pallets, f);
    Console.WriteLine($"CargoFit {f?.ToString() ?? "null"} => {fit.Status}");
}
