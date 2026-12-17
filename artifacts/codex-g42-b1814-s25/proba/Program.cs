using System;
using static Game.Gameplay.BulkDryReceipt;
using Feature = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE kg,bp; target=2 g");
foreach (Feature? declaration in new Feature?[] { null, Feature.None, Feature.LooseBulk })
foreach (int bp in new[] { 10000, 9994, 10001 })
{
    var batches = new[] { new Batch(1, bp), new Batch(1, bp) };
    var result = Calculate(declaration, batches, 2);
    Console.WriteLine($"{declaration?.ToString() ?? "null"} 2x(1,{bp}) {result}");
    var expected = declaration == null ? Status.Unknown :
        declaration == Feature.None ? Status.Incompatible :
        bp == 10001 ? Status.InvalidInput : Status.Accepted;
    long? grams = expected == Status.Accepted ? (bp == 9994 ? 1 : 0) : null;
    Require(result == (expected, grams, grams - 2));
}

const Feature bulk = Feature.LooseBulk;
var dry = new Batch(1, 0);
Require(Calculate(bulk, null, 0).Status == Status.InvalidInput);
Require(Calculate(bulk, Array.Empty<Batch>(), 0).Status == Status.InvalidInput);
Require(Calculate(bulk, new[] { dry }, -1).Status == Status.InvalidInput);
foreach (var bad in new[] { new Batch(0, 0), new Batch(-1, 0), new Batch(1, -1) })
    Require(Calculate(bulk, new[] { dry, bad }, 0).Status == Status.InvalidInput);
var edge = new Batch(long.MaxValue, 9990);
Require(Calculate(bulk, new[] { edge, new Batch(1, 9991) }, 0) == (Status.Accepted, long.MaxValue, long.MaxValue));
Require(Calculate(bulk, new[] { edge, dry }, 0).Status == Status.Overflow);
Require(Calculate(bulk, new[] { new Batch(long.MaxValue, 0) }, 0).Status == Status.Overflow);
var mixed = new[] { dry, new Batch(1, 9991) };
Require(Calculate(bulk | Feature.Pallets, mixed, 1) == (Status.Accepted, 1000L, 999L));
Require(mixed[0].MoistureBasisPoints == 0 && mixed[1].MoistureBasisPoints == 9991);
Console.WriteLine("PASS");

static void Require(bool ok, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
{
    if (!ok) throw new Exception($"Failed at line {line}");
}
