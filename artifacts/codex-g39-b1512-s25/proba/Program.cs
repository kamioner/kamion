using System;
using System.Linq;
using Game.Gameplay;

// WORKING_VALUE
var directory = new CompanyDirectory(CompanyDirectory.Schema, new[] {
    new CompanyDirectory.Gate("r","c","a",null,0,0,0),
    new CompanyDirectory.Gate("R","c","a",null,0,0,0),
    new CompanyDirectory.Gate("r","C","a",null,0,0,0),
    new CompanyDirectory.Gate("r","c","A",null,0,0,0)
});
GateWaypoint Point(string r = "r", string c = "c", string g = "a")
{
    if (!GateWaypoint.TryCreate(directory,r,c,g,out var point)) throw new Exception();
    return point;
}
string Key(GateWaypoint x) => x == null ? "-" : $"{x.RegionId}/{x.CompanyId}/{x.GateId}";
GateWaypoint[] twice = { Point(), Point() }, once = { Point() }, empty = {};
foreach (var (before, after) in new[] { (twice,once), (empty,empty), (once,twice),
    (twice,new[]{Point(),Point("R")}), (once,new[]{Point(c:"C")}),
    (once,new[]{Point(g:"A")}), (twice,new[]{Point(),Point()}) })
{
    var equal = before.Select(x => (x.RegionId,x.CompanyId,x.GateId))
        .SequenceEqual(after.Select(x => (x.RegionId,x.CompanyId,x.GateId)));
    Console.WriteLine($"[{string.Join(",",before.Select(Key))}] -> [{string.Join(",",after.Select(Key))}] equal={equal}");
}
