using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE declared refund_gr fee_gr ml gr_per_l fit");
foreach (F? declared in new F?[] { null, F.None, F.Pallets })
foreach (long refund in new long[] { 102, 101, 100 })
{
    var fit = CargoFit.Check(F.Pallets, declared).Status;
    Console.WriteLine($"{declared?.ToString() ?? "null"} {refund} 100 1 500 {fit}");
}
