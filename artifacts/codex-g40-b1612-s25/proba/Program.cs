using System;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE mm floor=20x20 A=(0,0,10,10) B=(9,10,10,10)");
foreach (var stops in new[] { (2,1), (1,1), (1,2) })
foreach (var declaration in new CargoFit.Feature?[] { null, CargoFit.Feature.None, CargoFit.Feature.Pallets })
{
    var fit = CargoFit.Check(CargoFit.Feature.Pallets, declaration);
    Console.WriteLine($"A,B stops={stops} declared={declaration?.ToString() ?? "null"} base={fit.Status}");
}
