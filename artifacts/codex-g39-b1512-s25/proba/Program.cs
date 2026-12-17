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
var expected = new[] { ("Shortened",1), ("Identical",0), ("Extended",1),
    ("Diverged",1), ("Diverged",0), ("Diverged",0), ("Identical",2) };
int index = 0;
foreach (var (before, after) in new[] { (twice,once), (empty,empty), (once,twice),
    (twice,new[]{Point(),Point("R")}), (once,new[]{Point(c:"C")}),
    (once,new[]{Point(g:"A")}), (twice,new[]{Point(),Point()}) })
{
    var equal = before.Select(x => (x.RegionId,x.CompanyId,x.GateId))
        .SequenceEqual(after.Select(x => (x.RegionId,x.CompanyId,x.GateId)));
    Console.WriteLine($"[{string.Join(",",before.Select(Key))}] -> [{string.Join(",",after.Select(Key))}] equal={equal}");
    var left = before.ToArray();
    var right = after.ToArray();
    var result = GatePlanDivergence.Compare(before, after);
    var (kind,n) = expected[index++];
    if (result.Kind.ToString() != kind || result.CommonPrefixLength != n ||
        result.FirstBefore != left.ElementAtOrDefault(n) || result.FirstAfter != right.ElementAtOrDefault(n) ||
        !left.SequenceEqual(before) || !right.SequenceEqual(after)) throw new Exception(kind);
    Console.WriteLine($"PASS {result.Kind} prefix={n} first={Key(result.FirstBefore)} -> {Key(result.FirstAfter)}");
}
void Reject<T>(GateWaypoint[] a, GateWaypoint[] b, string name) where T : ArgumentException
{
    try { GatePlanDivergence.Compare(a,b); }
    catch (T ex) when (ex.ParamName == name && ex.GetType() == typeof(T))
    {
        Console.WriteLine($"PASS {name} {typeof(T).Name}");
        return;
    }
    throw new Exception(name);
}
Reject<ArgumentNullException>(null,empty,"before");
Reject<ArgumentNullException>(empty,null,"after");
if (GateWaypoint.TryCreate(directory,"r","c","missing",out var missing)) throw new Exception();
Reject<ArgumentException>(new[]{Point("R"),missing},once,"before");
Reject<ArgumentException>(empty,new[]{missing},"after");
