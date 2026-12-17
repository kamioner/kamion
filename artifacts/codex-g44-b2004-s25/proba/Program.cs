using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE | declared | gross/tare sent | gross/tare received | tolerance (g) | CargoFit");
Check(null, 1200, 200, 1250, 300, 49);
Check(F.None, 1200, 200, 1250, 300, 49);
Check(F.Pallets, 1200, 200, 1250, 300, 49);
Check(F.Pallets, 1200, 200, 1250, 300, 50);
Check(F.Pallets, 1200, 200, 1351, 300, 50);
Check(F.Pallets, 1200, 200, 299, 300, 50);

static void Check(F? declared, long a, long b, long c, long d, long limit)
{
    var fit = CargoFit.Check(F.Pallets, declared);
    Console.WriteLine($"{declared?.ToString() ?? "null"} | {a}/{b} | {c}/{d} | {limit} | {fit.Status}");
}
