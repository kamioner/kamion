using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

var stack = new[] {
    (Id: "A", Kg: 80L, Limit: 100L, Stackable: true),
    (Id: "B", Kg: 60L, Limit: 50L, Stackable: false),
    (Id: "C", Kg: 50L, Limit: 0L, Stackable: false)
};
Console.WriteLine("WORKING_VALUE bottom up (ID, kg, limit kg, stackable)");
foreach (var p in stack) Console.WriteLine(p);
foreach (var d in new Feature?[] { null, Feature.None, Feature.Pallets })
    Console.WriteLine($"CargoFit {d?.ToString() ?? "null"} => {CargoFit.Check(Feature.Pallets, d).Status}");
var items = Array.ConvertAll(stack, p => new PalletStackSupport.Pallet(p.Id, p.Kg, p.Limit, p.Stackable));
var original = items.AsSpan().ToArray();
void Require(bool ok) { if (!ok) throw new Exception("Assertion failed"); }
void Reject<T>(Action action) where T : Exception
{
    try { action(); } catch (T) { return; }
    throw new Exception("Expected " + typeof(T));
}
foreach (var (d, expected) in new (Feature?, Verdict)[] {
    (null, Verdict.Unknown), (Feature.None, Verdict.Incompatible), (Feature.Pallets, Verdict.Compatible) })
{
    var (status, loads) = PalletStackSupport.Check(d, items);
    Console.WriteLine($"Stack {d?.ToString() ?? "null"} => {status}, rows={loads.Count}");
    Require(status == expected);
    if (expected != Verdict.Compatible)
    {
        Require(loads.Count == 0 && PalletStackSupport.Check(d, null).Status == expected);
        continue;
    }
    Require(loads.Count == 3);
    for (int i = 0; i < loads.Count; i++)
    {
        var row = loads[i];
        Console.WriteLine($"{row.Id} above={row.AboveKg} kg overload={row.Overloaded} forbidden={row.StackingViolation}");
        Require(row.Id == stack[i].Id && row.AboveKg == new long[] {110,50,0}[i]
            && row.Overloaded == (i == 0) && row.StackingViolation == (i == 1));
    }
}
PalletStackSupport.Load Bottom(params PalletStackSupport.Pallet[] s) =>
    PalletStackSupport.Check(Feature.Pallets, s).Loads[0];
Require(!Bottom(items[0],items[1]).Overloaded && !Bottom(items[0],items[2]).Overloaded);
var both = Bottom(new("D",1,0,false),items[2]);
Require(both.Overloaded && both.StackingViolation);
Reject<ArgumentNullException>(() => Bottom(null));
Reject<ArgumentException>(() => Bottom());
Reject<ArgumentException>(() => Bottom(items[0],items[0]));
Reject<ArgumentException>(() => Bottom(new PalletStackSupport.Pallet(" ",1,0,true)));
Reject<ArgumentOutOfRangeException>(() => Bottom(new PalletStackSupport.Pallet("D",0,0,true)));
Reject<ArgumentOutOfRangeException>(() => Bottom(new PalletStackSupport.Pallet("D",1,-1,true)));
Reject<OverflowException>(() => Bottom(items[0],new("D",long.MaxValue,0,true),items[2]));
Require(System.Linq.Enumerable.SequenceEqual(original,items));
Console.WriteLine("PASS");
