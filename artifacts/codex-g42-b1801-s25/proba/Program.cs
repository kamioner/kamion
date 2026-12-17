using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE | declared L g/L grossKg tareKg | CargoFit");
void Check(F? declared, int liters, int density, int gross, int tare)
{
    var fit = CargoFit.Check(F.LooseBulk, declared);
    Console.Write($"{declared?.ToString() ?? "null"} {liters} {density} {gross} {tare} | {fit.Status}");
    Console.WriteLine();
}
Check(null, 3, 666, 10, 8);
Check(F.None, 3, 666, 10, 8);
Check(F.LooseBulk, 3, 666, 10, 8);
Check(F.LooseBulk, 3, 666, 10, 9);
Check(F.LooseBulk, 3, 666, 10, 11);
Check(F.LooseBulk, 4, 750, 10, 8);
