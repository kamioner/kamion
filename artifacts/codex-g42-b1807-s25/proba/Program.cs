using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE | okna [s,s) kg/s");
foreach (F? declared in new F?[] { null, F.None, F.LooseBulk })
foreach (long target in new long[] { 6, 11, 17 })
{
    var fit = CargoFit.Check(F.LooseBulk, declared).Status;
    Console.Write($"{declared?.ToString() ?? "null"} | {target} kg | [2,5) 2, [5,7) 0, [10,12) 4 | {fit}");
    Console.WriteLine();
}
