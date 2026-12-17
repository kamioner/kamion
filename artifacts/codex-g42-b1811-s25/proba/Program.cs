using System;
using static Game.Gameplay.BulkRouteCap;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE kg: tara 10000, ladunek 6000, odcinki ID/limit/zmiana");
var route = new (string, long, long)[] { ("A",16000,0), ("B",12000,-4000), ("b",14000,3000), ("C",16000,2000) };
foreach (var leg in route) Console.WriteLine(leg);
foreach (F? f in new F?[] { null, F.None, F.LooseBulk })
    Console.WriteLine($"{f?.ToString() ?? "null"}: {CargoFit.Check(F.LooseBulk, f).Status}");

void Check(Status expected, F? declared, long tare, long cargo,
    (string, long, long)[] legs, long? peak = null)
{
    var r = Evaluate(declared, tare, cargo, legs);
    if (r.Outcome != expected || r.PeakGrossKg != peak || r.First.HasValue != (expected == Status.Exceeded))
        throw new Exception($"Expected {expected}, got {r}");
    if (r.First is Breach b)
    {
        if (b.Index != 2 || !StringComparer.Ordinal.Equals(b.Id, "b") || b.LimitKg != 14000 || b.ExcessKg != 1000)
            throw new Exception("Wrong breach");
        Console.WriteLine($"index={b.Index} id={b.Id} limit={b.LimitKg} excess={b.ExcessKg}");
    }
    Console.WriteLine($"PASS {expected} peak={peak}");
}
const F bulk = F.LooseBulk;
var snapshot = System.Linq.Enumerable.ToArray(route);
Check(Status.Unknown, null, 10000, 6000, route);
Check(Status.Incompatible, F.None, 10000, 6000, route);
Check(Status.Exceeded, bulk, 10000, 6000, route, 17000);
if (!System.Linq.Enumerable.SequenceEqual(route, snapshot)) throw new Exception("Mutation");
Check(Status.WithinLimits, bulk, 10000, 6000, route[..2], 16000);
Check(Status.WithinLimits, bulk, 10000, 6000, route[1..2], 12000);
Check(Status.InvalidInput, bulk, 1, long.MaxValue, route);
Check(Status.InvalidInput, bulk, 1, 0, null);
Check(Status.InvalidInput, bulk, 1, 0, []);
Check(Status.InvalidInput, bulk, 0, 0, route);
Check(Status.InvalidInput, bulk, 1, -1, route);
Check(Status.InvalidInput, bulk, 1, 0, [(" ",1,0)]);
Check(Status.InvalidInput, bulk, 1, 0, [("A",0,0)]);
Check(Status.InvalidInput, bulk, 1, 1, [("A",1,0),("A",1,-2)]);
Check(Status.InvalidInput, bulk, 1, 1, [("A",1,long.MinValue)]);
Check(Status.InvalidInput, bulk, 1, 0, [("A",1,long.MaxValue)]);
Check(Status.WithinLimits, bulk, 1, 0, [("A",long.MaxValue,long.MaxValue-1)], long.MaxValue);
Check(Status.Unknown, (F)8, 0, -1, null);
Check(Status.Incompatible, F.None, 0, -1, null);
