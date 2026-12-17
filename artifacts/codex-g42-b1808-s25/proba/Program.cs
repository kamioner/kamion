using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using O = Game.Gameplay.BulkBucketPlan.Outcome;

Console.WriteLine("WORKING_VALUE: declared bucketKg minKg maxKg freeKg | CargoFit | plan");
var cases = new (F?, long, long, long, long, O, long, long)[] {
    (null, 100, 150, 400, 300, O.Unknown, 0, 0),
    (F.None, 100, 150, 400, 300, O.Incompatible, 0, 0),
    (F.LooseBulk, 100, 150, 400, 300, O.Available, 2, 3),
    (F.LooseBulk, 100, 201, 299, 400, O.NoOption, 0, 0),
    (F.LooseBulk, 0, 150, 400, 300, O.InvalidInput, 0, 0),
    (F.LooseBulk, 100, 300, 300, 300, O.Available, 3, 3),
    ((F)12, 0, 1, 2, 3, O.Unknown, 0, 0),
    (F.None, 0, 1, 2, 3, O.Incompatible, 0, 0),
    (F.LooseBulk | F.Pallets, 100, 0, 299, 400, O.Available, 1, 2),
    (F.LooseBulk, 100, 300, 400, 299, O.NoOption, 0, 0),
    (F.LooseBulk, 100, 0, 400, 0, O.NoOption, 0, 0),
    (F.LooseBulk, -1, 0, 1, 1, O.InvalidInput, 0, 0),
    (F.LooseBulk, 1, -1, 1, 1, O.InvalidInput, 0, 0),
    (F.LooseBulk, 1, 2, 1, 1, O.InvalidInput, 0, 0),
    (F.LooseBulk, 1, 0, 1, -1, O.InvalidInput, 0, 0),
    (F.LooseBulk, 1, long.MaxValue, long.MaxValue, long.MaxValue, O.Available, long.MaxValue, long.MaxValue),
    (F.LooseBulk, 2, long.MaxValue, long.MaxValue, long.MaxValue, O.NoOption, 0, 0),
};
foreach (var (declared, bucket, min, max, free, status, first, last) in cases)
{
    var fit = CargoFit.Check(F.LooseBulk, declared).Status;
    var plan = BulkBucketPlan.Calculate(declared, bucket, min, max, free);
    Console.WriteLine($"{declared?.ToString() ?? "null"} {bucket} {min} {max} {free} | {fit} | {plan}");
    if (plan != (status, first, last)) throw new Exception($"Expected {(status, first, last)}");
}
Console.WriteLine($"PASS {cases.Length}");
