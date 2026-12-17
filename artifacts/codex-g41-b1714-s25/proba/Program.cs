using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE: handover=100s gap<=5s tolerance=3 tenths; A=(second,exclusive expiry,tenths); B=(95,101,-20)");
foreach (var (declared, expiry) in new (F?, int)[] {
    (null,101), (F.None,101), (F.Refrigeration,101), (F.Refrigeration,100) })
{
    var fit = CargoFit.Check(F.Refrigeration, declared);
    Console.WriteLine($"{declared?.ToString() ?? "null"} A=[(101,110,50),({Math.Min(100,expiry-1)},{expiry},-17)] => {fit.Status}");
}
