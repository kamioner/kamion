using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

const F bulk = F.LooseBulk;
Console.WriteLine("WORKING_VALUE kg min_g/L max_g/L capacity_L declared CargoFit");
Check(1, 300, 600, 4, bulk);
Check(1, 300, 600, 2, bulk);
Check(1, 300, 600, 1, bulk);
Check(1, 600, 300, 4, bulk);
Check(1, 300, 600, 4, null);
Check(1, 300, 600, 4, F.None);

void Check(long kg, long low, long high, long capacity, F? declared)
{
    var before = CargoFit.Check(bulk, declared).Status;
    Console.WriteLine($"{kg} {low} {high} {capacity} {declared?.ToString() ?? "null"} {before}");
}
