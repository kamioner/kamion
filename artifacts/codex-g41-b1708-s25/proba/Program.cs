using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var input = new (long From, long To, int Temp)[] {
    (8,12,51), (2,4,18), (0,2,19), (4,8,52), (13,21,55),
    (21,22,50), (22,23,51), (23,24,20), (24,25,19)
};
Console.WriteLine("WORKING_VALUE [20,50] (s,s,0.1 C): " + string.Join(", ", input));
foreach (F? f in new F?[] { null, F.None, F.Refrigeration })
    Console.WriteLine($"{f?.ToString() ?? "null"} -> {CargoFit.Check(F.Refrigeration, f).Status}");
