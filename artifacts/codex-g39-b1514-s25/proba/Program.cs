using System;
using System.Linq;
using Game.Gameplay;
using Status = Game.Gameplay.GateReturnLookup.Status;

// WORKING_VALUE
var directory = new CompanyDirectory(CompanyDirectory.Schema,
    new[] { "RFA", "rFA", "RfA", "RFa" }.Select(k =>
        new CompanyDirectory.Gate(k[..1], k[1..2], k[2..], null, 0, 0, 0)));
GateWaypoint Make(string k)
{
    GateWaypoint.TryCreate(directory, k[..1], k[1..2], k[2..], out var point);
    return point;
}
void Check(string keys, int start, Status state, int? index = null, int? between = null,
    bool? changed = null, string gate = null)
{
    var plan = keys?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Make).ToArray();
    var before = plan?.ToArray();
    var result = GateReturnLookup.FindNext(plan, start);
    Console.Write($"[{keys ?? "null"}] start={start} {result} ");
    if (result != (state, index, between, changed, gate) ||
        (plan != null && !plan.SequenceEqual(before)))
        throw new Exception("Unexpected return or modified plan");
    Console.WriteLine("PASS");
}

Check("RFA rFA RfA RFa RFA", 0, Status.Found, 3, 2, true, "a");
Check("RFA RFA", 1, Status.EndOfPlan);
Check("RFA XXX RFa", 0, Status.Gap);
Check("XXX RFA RFA XXX", 1, Status.Found, 2, 0, false, "A");
Check("RFA rFA", 0, Status.EndOfPlan);
Check("XXX", 0, Status.Gap);
Check("RFA", -1, Status.InvalidIndex);
Check("RFA", 1, Status.InvalidIndex);
Check("", 0, Status.InvalidIndex);
Check(null, 0, Status.InvalidPlan);
