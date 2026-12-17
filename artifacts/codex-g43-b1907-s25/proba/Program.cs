using System;
using System.Linq;
using Game.Gameplay;
using static Game.Gameplay.CrateHubMatch;
using static Game.Gameplay.CargoFit.Feature;

// WORKING_VALUE
var load = new[] { ("A","X",2L), ("B","Y",3L) };
var both = new[] { ("A","X"), ("B","Y") };
var c = new Hub("C",1,4,both);
var all = new[] { new Hub("a",20,5,both), new Hub("Z",20,5,both), c,
    new Hub("D",2,3,new[] { ("A","Y"), ("B","X") }), new Hub("A",21,5,both) };
void Check(bool ok) { if (!ok) throw new Exception("FAIL"); }
void Throws<T>(Action action) where T : Exception
{
    try { action(); } catch (T e) when (e.GetType() == typeof(T)) { return; }
    throw new Exception(typeof(T).Name);
}
foreach (var hubs in new[] { all, new[] { c }, Array.Empty<Hub>() })
foreach (var declared in new CargoFit.Feature?[] { null, None, Pallets })
{
    var before = CargoFit.Check(Pallets, declared);
    var result = Match(declared,load,hubs);
    Console.WriteLine($"N={hubs.Length} {declared?.ToString() ?? "null"} przed={before.Status} po={result.Status} ID={result.BestId ?? "-"} ocen={result.Points.Count}");
    Check(before.Status == result.Status);
    Check(result.Points.Count == (declared == Pallets ? hubs.Length : 0));
    Check(result.BestId == (declared == Pallets && hubs == all ? "Z" : null));
}
Check(Match(null,null,null).Status == CargoFit.Verdict.Unknown);
Check(Match(None,null,null).Status == CargoFit.Verdict.Incompatible);
var points = Match(Pallets,load,all).Points;
Check(string.Join(",",points.Select(p=>p.Id)) == "C,D,Z,a,A");
Check(points[0].ExcessPieces == 1 && points[0].Missing.Count == 0);
Check(points[1].ExcessPieces == 2 && points[1].Missing.SequenceEqual(load));
Check(all[0].Id == "a" && Match(Pallets,load,all.Reverse().ToArray()).BestId == "Z");
var split = new[] { ("B","Y",3L), ("A","X",1L), ("A","X",1L) };
var point = Match(Pallets,split,new[] { new Hub("H",0,0,new[] { ("a","X") }) }).Points.Single();
Check(point.ExcessPieces == 5 && point.Missing.SequenceEqual(load) && split[0].Item1 == "B");
Throws<ArgumentNullException>(()=>Match(Pallets,load,null));
Throws<ArgumentException>(()=>Match(Pallets,load,new[] { c,c }));
Throws<ArgumentException>(()=>Match(Pallets,new[] { (" ","X",1L) },all));
Throws<ArgumentOutOfRangeException>(()=>Match(Pallets,load,new[] { new Hub("H",-1,5,both) }));
Throws<ArgumentOutOfRangeException>(()=>Match(Pallets,new[] { ("A","X",0L) },all));
Throws<OverflowException>(()=>Match(Pallets,new[] { ("A","X",long.MaxValue), ("B","Y",1L) },all));
Console.WriteLine("PASS C +1, D +2 missing A/X x2 B/Y x3; order, aggregation, validation, overflow");
