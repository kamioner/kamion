using P = Game.Gameplay.PalletFloorBounds.Placement;
using Bounds = Game.Gameplay.PalletFloorBounds;
using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

Console.WriteLine("WORKING_VALUE mm floor=100x200 (id,x,y,w,d)");
var inputs = new[] { ("A",-3,-7,40,60), ("B",60,140,40,60), ("C",60,140,60,40), ("D",80,190,40,60) };
foreach (var row in inputs) Console.WriteLine(row);
foreach (var f in new Feature?[] { null, Feature.None, Feature.Pallets })
{
    var status = Check(Feature.Pallets, f).Status;
    Console.WriteLine($"{f?.ToString() ?? "null"} before={status}");
}

var rows = Array.ConvertAll(inputs, v => new PalletFloorBounds.Placement(v.Item1,v.Item2,v.Item3,v.Item4,v.Item5));
var copy = (P[])rows.Clone();
var expected = new[] { (3L,0L,7L,0L), (0L,0L,0L,0L), (0L,20L,0L,0L), (0L,20L,0L,50L) };
foreach (var (f, verdict) in new (Feature?, Verdict)[] {
    (null,Verdict.Unknown), (Feature.None,Verdict.Incompatible), (Feature.Pallets,Verdict.Compatible) })
{
    var (status, map) = PalletFloorBounds.Check(f,100,200,rows);
    Console.WriteLine($"after={status} count={map.Count} (left,right,rear,front)");
    if (status != verdict || map.Count != (verdict == Verdict.Compatible ? rows.Length : 0)) throw new Exception();
    for (int i=0; i<map.Count; i++)
    {
        string id = inputs[i].Item1;
        Console.WriteLine($"{id} {map[id]}");
        if (map[id] != expected[i]) throw new Exception(id);
    }
}

if (!System.Linq.Enumerable.SequenceEqual(copy, rows)) throw new Exception("input");
foreach (var f in new Feature?[] { null, Feature.None, (Feature)8 })
{
    var gate = Bounds.Check(f,0,0,null);
    if (gate.Status != (f == Feature.None ? Verdict.Incompatible : Verdict.Unknown) || gate.ById.Count != 0)
        throw new Exception("gate");
}
var extreme = new P("X", int.MinValue, int.MaxValue, 1, int.MaxValue);
var x = Bounds.Check(Feature.Pallets | Feature.Refrigeration,1,1,new[] { extreme }).ById["X"];
Console.WriteLine($"X {x}");
if (x != (2147483648L,0L,0L,4294967293L)) throw new Exception("overflow");

static void Reject<T>(Action action) where T : ArgumentException
{
    try { action(); }
    catch (T e) when (e.GetType() == typeof(T)) { return; }
    throw new Exception("expected " + typeof(T));
}
const Feature pallets = Feature.Pallets;
Reject<ArgumentNullException>(() => Bounds.Check(pallets,1,1,null));
Reject<ArgumentOutOfRangeException>(() => Bounds.Check(pallets,0,1,rows));
Reject<ArgumentOutOfRangeException>(() => Bounds.Check(pallets,1,-1,rows));
foreach (var bad in new[] { rows[0], new P(" ",0,0,1,1), new P("B",0,0,0,1), new P("B",0,0,1,-1) })
    Reject<ArgumentException>(() => Bounds.Check(pallets,1,1,new[] { rows[0],bad }));
Console.WriteLine("PASS geometry, gate, unchanged input, extremes, invalid data");
