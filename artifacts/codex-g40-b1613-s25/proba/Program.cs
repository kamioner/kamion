using System.Linq;
using static Game.Gameplay.PalletScanReconcile;
using V = Game.Gameplay.CargoFit.Verdict;
using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var plan = new[] { "B", "A", "a", "C", "D" };
var scans = new[] { "A", "X", "X", "A", "X" };
Console.WriteLine($"WORKING_VALUE plan=[{string.Join(",",plan)}] scans=[{string.Join(",",scans)}]");
foreach (var declared in new F?[] { null, F.None, F.Pallets })
{
    var status = CargoFit.Check(F.Pallets, declared).Status;
    Console.WriteLine($"base {declared?.ToString() ?? "null"}: {status}, count deficit={(status == CargoFit.Verdict.Compatible ? Math.Max(0,plan.Length-scans.Length).ToString() : "-")}");
}

void Require(bool ok)
{
    if (!ok) throw new Exception("Assertion failed");
}
void Reject<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T e) when (e.GetType() == typeof(T)) { return; }
    throw new Exception($"Expected {typeof(T)}");
}
foreach (var (feature, expected) in new (F?, V)[] {
    (null,V.Unknown), (F.None,V.Incompatible), (F.Pallets,V.Compatible), ((F)8,V.Unknown) })
{
    var r = Check(feature,plan,scans);
    Console.WriteLine($"after {feature?.ToString() ?? "null"}: {r.Status} missing=[{string.Join(",",r.Missing)}] foreign=[{string.Join(",",r.Foreign)}] repeats={string.Join(",",r.Repeats)}");
    Require(r.Status == expected);
    if (expected != V.Compatible)
    {
        Require(Check(feature,null,null).Status == expected);
        Require(!r.Missing.Any() && !r.Foreign.Any() && !r.Repeats.Any());
        continue;
    }
    Require(r.Missing.SequenceEqual(new[]{"B","a","C","D"}) && r.Foreign.SequenceEqual(new[]{"X"}));
    Require(r.Repeats.Count == 2 && r.Repeats["X"] == 2 && r.Repeats["A"] == 1);
}
Require(string.Join(",",plan)=="B,A,a,C,D" && string.Join(",",scans)=="A,X,X,A,X");
var empty = Array.Empty<string>();
var ids = new[]{"Z","z"};
Require(Check(F.Pallets,ids,empty).Missing.SequenceEqual(ids));
Require(Check(F.Pallets,empty,ids).Foreign.SequenceEqual(ids));
var full = Check(F.Pallets | F.Refrigeration,ids,new[]{"z","Z"});
Require(full.Status == V.Compatible && !full.Missing.Any() && !full.Foreign.Any() && !full.Repeats.Any());
Reject<ArgumentNullException>(()=>Check(F.Pallets,null,empty));
Reject<ArgumentNullException>(()=>Check(F.Pallets,empty,null));
Reject<ArgumentException>(()=>Check(F.Pallets,new[]{"A","A"},empty));
foreach (string id in new[]{null,""," "})
{
    Reject<ArgumentException>(()=>Check(F.Pallets,new[]{id},empty));
    Reject<ArgumentException>(()=>Check(F.Pallets,empty,new[]{id}));
}
Console.WriteLine("PASS");
