using System;
using System.Linq;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using static Game.Gameplay.BulkBinDraw;

var bins = new[] { new Bin("Z","w",70,20), new Bin("A","W",90,0),
    new Bin("B","w",5,10), new Bin("a","w",80,20) };
var snapshot = bins.ToArray();
Console.WriteLine("WORKING_VALUE kg: " + string.Join(" ", bins.Select(b =>
    $"{b.Id}/{b.GradeId}/{b.StockKg}/{b.ReserveKg}")) + " (id/grade/stock/reserve)");
foreach (F? declared in new F?[] { null, F.None, F.LooseBulk })
foreach (long kg in new long[] { 75, 125 })
{
    var r = Plan(declared, "w", kg, bins);
    Console.WriteLine($"{declared?.ToString() ?? "null"} w {kg}: {r.Status} [{string.Join(", ", r.Draws)}] shortage={r.ShortageKg?.ToString() ?? "null"}");
    Check(r.Status == (declared == null ? V.Unknown : declared == F.None ? V.Incompatible : V.Compatible));
    if (declared == F.LooseBulk)
        Check(r.Draws.SequenceEqual(new[] { ("Z",50L), ("a",kg == 75 ? 25L : 60L) })
            && r.ShortageKg == (kg == 75 ? 0 : 15));
    else Check(r.Draws.Count == 0 && r.ShortageKg == null);
    Check(snapshot.SequenceEqual(bins));
}
Check(Plan(null, null, -1, null).Status == V.Unknown);
Check(Plan(F.LooseBulk,"w",0,bins).Draws.Count == 0);
Check(Plan(F.LooseBulk,"w",7,Array.Empty<Bin>()).ShortageKg == 7);
var max = Plan(F.LooseBulk | F.Pallets,"w",long.MaxValue,new[] {
    new Bin("x","w",long.MaxValue,1), new Bin("y","w",long.MaxValue,0) });
Check(max.ShortageKg == 0 && max.Draws.SequenceEqual(new[] { ("x",long.MaxValue-1), ("y",1L) }));
Reject(() => Plan(F.LooseBulk," ",1,bins));
Reject(() => Plan(F.LooseBulk,"w",-1,bins));
Reject(() => Plan(F.LooseBulk,"w",1,null));
foreach (var bad in new[] { default(Bin), bins[0], new Bin("x","",1,0),
    new Bin("x","w",-1,0), new Bin("x","w",1,-1) })
    Reject(() => Plan(F.LooseBulk,"w",1,new[] { bins[0], bad }));
Console.WriteLine("PASS");
static void Check(bool ok) { if (!ok) throw new Exception("Assertion failed"); }
static void Reject(Action action)
{
    try { action(); }
    catch (ArgumentException) { return; }
    throw new Exception("Expected ArgumentException");
}
