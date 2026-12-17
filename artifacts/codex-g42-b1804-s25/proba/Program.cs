using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE kg: Z/w/70/20 A/W/90/0 B/w/5/10 a/w/80/20 (id/grade/stock/reserve)");
foreach (F? declared in new F?[] { null, F.None, F.LooseBulk })
foreach (long kg in new long[] { 75, 125 })
{
    var status = CargoFit.Check(F.LooseBulk, declared).Status;
    Console.WriteLine($"{declared?.ToString() ?? "null"} w {kg}: {status}");
}
