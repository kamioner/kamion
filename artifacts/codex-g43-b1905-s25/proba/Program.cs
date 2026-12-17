using System;
using System.Collections.Generic;
using System.Linq;
using static Game.Gameplay.CrateSlotDemand;
using static Game.Gameplay.CargoFit;
using Game.Gameplay;

var batches = new[] { ("a","X",4L), ("A","X",6L), ("A","Y",3L), ("A","X",4L) };
const int available = 2;
Console.WriteLine("WORKING_VALUE Pallets, limit 2, X=10 Y=5");
if (CargoFit.Check(CargoFit.Feature.Pallets, CargoFit.Feature.Pallets).Status != CargoFit.Verdict.Compatible)
    throw new Exception();
long slots = 0, free = 0;
foreach (var (owner,type,count) in batches)
{
    Console.WriteLine($"{owner}/{type} {count}");
    int capacity = type == "X" ? 10 : 5;
    int needed = (int)Math.Ceiling((decimal)count / capacity);
    slots += needed;
    free += needed * capacity - count;
}
Console.WriteLine($"Osobno: miejsca {slots}, wolne sztuki {free}, brak {Math.Max(0, slots-available)}");

var limits = new Dictionary<string,long> { ["X"]=10, ["Y"]=5 };
var original = batches.ToArray();
var result = Calculate(Feature.Pallets, available, batches, limits);
Console.WriteLine($"Razem: miejsca {result.RequiredSlots}, wolne sztuki {result.FreeUnits}, brak {result.MissingSlots}");
foreach (var row in result.Groups)
    Console.WriteLine($"{row.OwnerId}/{row.TypeId} {row.Units} szt., miejsca {row.Slots}, wolne {row.FreeUnits}");
CheckResult(result.Status == Verdict.Compatible && result.RequiredSlots == 3 &&
    result.FreeUnits == 8 && result.MissingSlots == 1 && batches.SequenceEqual(original));
CheckResult(result.Groups.Select(g => (g.OwnerId,g.TypeId,g.Units,g.Slots,g.FreeUnits))
    .SequenceEqual(new[] { ("A","X",10L,1L,0L), ("A","Y",3L,1L,2L), ("a","X",4L,1L,6L) }));
CheckResult(result.Groups.SequenceEqual(Calculate(Feature.Pallets, available, batches.Reverse(), limits).Groups));

void CheckResult(bool ok) { if (!ok) throw new Exception("Błąd asercji"); }
foreach (var (feature, expected) in new[] { ((Feature?)null, Verdict.Unknown), (Feature.None, Verdict.Incompatible), ((Feature)8, Verdict.Unknown) })
{
    var blocked = Calculate(feature, -1, null, null);
    CheckResult(blocked.Status == expected && blocked.Groups.Count == 0 &&
        blocked.RequiredSlots == null && blocked.FreeUnits == null && blocked.MissingSlots == null);
}
var empty = Calculate(Feature.Pallets, 0, Array.Empty<(string,string,long)>(), limits);
CheckResult(empty.RequiredSlots == 0 && empty.FreeUnits == 0 && empty.MissingSlots == 0);
var large = Calculate(Feature.Pallets, long.MaxValue, new[] { ("A","X",long.MaxValue) }, limits);
CheckResult(large.RequiredSlots == long.MaxValue / 10 + 1 && large.FreeUnits == 3 && large.MissingSlots == 0);
Expect<ArgumentException>(() => Calculate(Feature.Pallets, 0, new[] { ("A","x",1L) }, new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase) { ["X"]=1 }));
Expect<ArgumentException>(() => Calculate(Feature.Pallets, 0, batches, new Dictionary<string,long> { ["X"]=0 }));
Expect<ArgumentException>(() => Calculate(Feature.Pallets, 0, new[] { (" ","X",1L) }, limits));
Expect<ArgumentException>(() => Calculate(Feature.Pallets, 0, new[] { ("A","X",-1L) }, limits));
Expect<ArgumentOutOfRangeException>(() => Calculate(Feature.Pallets, -1, batches, limits));
Expect<ArgumentNullException>(() => Calculate(Feature.Pallets, 0, null, limits));
Expect<ArgumentNullException>(() => Calculate(Feature.Pallets, 0, batches, null));
Expect<OverflowException>(() => Calculate(Feature.Pallets, 0, new[] { ("A","X",long.MaxValue), ("A","X",1L) }, limits));
Expect<OverflowException>(() => Calculate(Feature.Pallets, 0, new[] { ("A","X",long.MaxValue), ("B","X",1L) }, new Dictionary<string,long> { ["X"]=1 }));
Expect<OverflowException>(() => Calculate(Feature.Pallets, 0, new[] { ("A","X",1L), ("B","X",1L) }, new Dictionary<string,long> { ["X"]=long.MaxValue }));
Console.WriteLine("PASS: grupy, kolejność, wejścia, deklaracje, walidacja i granice long");

void Expect<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception(typeof(T).Name);
}
