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
