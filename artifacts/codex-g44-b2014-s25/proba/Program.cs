using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var inputs = new[] { "2,A,Accept,10", "3,A,Reopen,70;1,A,Open,10;2,A,Dismiss,30" };
foreach (var input in inputs)
foreach (F? declared in new F?[] { null, F.None, F.Pallets })
{
    var fit = CargoFit.Check(F.Pallets, declared).Status;
    Console.WriteLine($"WORKING_VALUE now=100 {input} {declared?.ToString() ?? "null"} => {fit}");
}
