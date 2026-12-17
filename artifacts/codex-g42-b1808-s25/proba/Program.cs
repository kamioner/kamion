using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE: declared bucketKg minKg maxKg freeKg | CargoFit");
foreach (var (declared, bucket, min, max, free) in new (F?, long, long, long, long)[] {
    (null, 100, 150, 400, 300),
    (F.None, 100, 150, 400, 300),
    (F.LooseBulk, 100, 150, 400, 300),
    (F.LooseBulk, 100, 201, 299, 400),
    (F.LooseBulk, 0, 150, 400, 300),
    (F.LooseBulk, 100, 300, 300, 300)
})
{
    var fit = CargoFit.Check(F.LooseBulk, declared).Status;
    Console.WriteLine($"{declared?.ToString() ?? "null"} {bucket} {min} {max} {free} | {fit}");
}
