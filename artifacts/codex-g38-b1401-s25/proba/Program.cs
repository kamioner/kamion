using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

const Feature outbound = Feature.Pallets;
const Feature inbound = Feature.Pallets | Feature.Refrigeration;
const Feature trailer = Feature.Pallets;
Console.WriteLine($"WORKING_VALUE outbound={outbound}, inbound=({inbound}), trailer={trailer}");
foreach (var load in new[] { outbound, inbound })
{
    var leg = CargoFit.Check(load, trailer);
    Console.WriteLine($"CargoFit ({load}) => {leg.Status} [{string.Join(", ", leg.Missing)}]");
}
