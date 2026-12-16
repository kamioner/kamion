using System;
using System.Linq;
using Game.Gameplay;

// WORKING_VALUE
var directory = new CompanyDirectory(CompanyDirectory.Schema,
    new[] { "RFA", "rFA", "RfA", "RFa" }.Select(k =>
        new CompanyDirectory.Gate(k[..1], k[1..2], k[2..], null, 0, 0, 0)));
GateWaypoint Make(string k)
{
    GateWaypoint.TryCreate(directory, k[..1], k[1..2], k[2..], out var point);
    return point;
}
foreach (var (keys, start) in new[] {
    ("RFA rFA RfA RFa RFA", 0), ("RFA RFA", 1), ("RFA XXX RFa", 0),
    ("XXX RFA RFA XXX", 1), ("RFA rFA", 0), ("XXX", 0), ("RFA", -1),
    ("RFA", 1), ("", 0), (null, 0) })
{
    var plan = keys?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Make).ToArray();
    Console.Write($"[{keys ?? "null"}] start={start} ");
    if (plan == null || start < 0 || start >= plan.Length || plan[start] == null)
        Console.WriteLine("invalid");
    else
    {
        int i = Array.FindIndex(plan, start + 1, p => p?.CompanyId == plan[start].CompanyId);
        Console.WriteLine(i < 0 ? "end" : $"index={i} between={i-start-1} changed={plan[i].GateId != plan[start].GateId}");
    }
}
