using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

Console.WriteLine("WORKING_VALUE gr | ID:szt*wartosc/limit | wspolny 900");
foreach (var sample in new[] { "a:3*200/600 A:4*250/500", "A:0*250/500",
    $"A:2*{long.MaxValue}/500", $"A:1*{long.MaxValue}/500 a:1*1/1" })
foreach (var (declared, expected) in new (F?, V)[] {
    (null, V.Unknown), (F.None, V.Incompatible), (F.Pallets, V.Compatible) })
{
    var status = CargoFit.Check(F.Pallets, declared).Status;
    if (status != expected) throw new Exception(sample);
    Console.WriteLine($"{sample} | {declared?.ToString() ?? "null"} | {status} | brak wyceny");
}
