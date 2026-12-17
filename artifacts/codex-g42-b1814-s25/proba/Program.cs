using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

Console.WriteLine("WORKING_VALUE kg,bp; target=2 g");
foreach (Feature? declaration in new Feature?[] { null, Feature.None, Feature.LooseBulk })
foreach (int bp in new[] { 10000, 9994, 10001 })
{
    var status = Check(Feature.LooseBulk, declaration).Status;
    Console.WriteLine($"{declaration?.ToString() ?? "null"} 2x(1,{bp}) {status}");
}
