using System;
using Game.Gameplay;
using Gate = Game.Gameplay.CompanyDirectory.Gate;

static GateWaypoint[] Sample(params Gate[] gates)
{
    var directory = new CompanyDirectory(CompanyDirectory.Schema, gates);
    return Array.ConvertAll(gates, g =>
    {
        if (!GateWaypoint.TryCreate(directory, g.RegionId, g.CompanyId, g.GateId, out var point))
            throw new Exception("Missing sample");
        return point;
    });
}

Console.WriteLine("WORKING_VALUE (East, North, Height) m");
var before = Sample(new Gate("r","c","A","",10,20,7), new Gate("r","c","B","",1,2,3), new Gate("r","c","C","",0,0,0));
var after = Sample(new Gate("r","c","c","",0,0,0), new Gate("r","c","B","",1,2,5), new Gate("r","c","A","",7,24,6));
foreach (var list in new[]{before,after})
{
    Console.WriteLine(list == before ? "before" : "after");
    foreach (var w in list)
        Console.WriteLine($"{w.RegionId}/{w.CompanyId}/{w.GateId} {w.GlobalPosition}");
}

static void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
    Console.WriteLine("PASS " + label);
}
static void Reject<T>(Action action, string label) where T : Exception
{
    try { action(); }
    catch (T) { Check(true, label); return; }
    throw new Exception(label);
}

var result = GatePositionRevision.Compare(before, after);
Check(result.Common.Count == 2 && result.Removed.Count == 1 && result.Added.Count == 1, "common=2 removed=1 added=1");
var a = result.Common[0];
var b = result.Common[1];
Check(a.Before == before[0] && a.After == after[2] && a.East == -3 && a.North == 4 && a.HorizontalDistance == 5 && a.Height == -1, "A east=-3 north=4 horizontal=5 height=-1");
Check(b.HorizontalDistance == 0 && b.Height == 2, "B horizontal=0 height=+2");
Check(result.Removed[0].GateId == "C" && result.Added[0].GateId == "c", "C removed, c added");
Check(before[0].GateId == "A" && after[0].GateId == "c", "order preserved");
var other = Sample(new Gate("R","c","A","",10,20,7), new Gate("r","C","A","",10,20,7));
Check(GatePositionRevision.Compare(before,other).Added.Count == 2, "ordinal region and company");
var empty = Array.Empty<GateWaypoint>();
Check(GatePositionRevision.Compare(empty,empty).Common.Count == 0, "empty snapshots");
var dup = new[]{a.Before,a.Before};
Reject<ArgumentException>(() => GatePositionRevision.Compare(dup,after),"duplicate before");
Reject<ArgumentException>(() => GatePositionRevision.Compare(before,dup),"duplicate after");
Reject<ArgumentNullException>(() => GatePositionRevision.Compare(null,after),"missing snapshot");
Reject<ArgumentException>(() => GatePositionRevision.Compare(before,new GateWaypoint[]{null}),"missing point");
var max = Sample(new Gate("r","c","A","",double.MaxValue,0,0));
var min = Sample(new Gate("r","c","A","",-double.MaxValue,0,0));
Reject<OverflowException>(() => GatePositionRevision.Compare(min,max),"overflow");
