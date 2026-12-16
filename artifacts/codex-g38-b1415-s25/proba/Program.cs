using System;
using System.Linq;
using Game.Gameplay;

var index = new BackhaulIndex(new[] {
    ("A","D","B",true), ("B","D","B",true), ("C","D","B",true),
    ("X","D","B",false)
});
var times = new[] { ("A",114d,15d), ("B",115d,15d), ("C",130d,15d) };
double now = 100;
Console.WriteLine($"WORKING_VALUE now={now} (ID, deadline, travel)={string.Join(", ", times)}");
var ids = index.Find("D","B");
Console.WriteLine("Find D->B: " + string.Join(", ", ids));
if (!ids.SequenceEqual(new[]{"A","B","C"})) throw new Exception("Find");

void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}
var copy = times.ToArray();
var result = new BackhaulDepartureSlack(index,"D","B",now,times);
Console.WriteLine("Slack: " + string.Join(", ", result.Slacks) + " urgent=" + result.MostUrgent);
Check(result.Slacks.SequenceEqual(new[]{("A",-1d),("B",0d),("C",15d)}) &&
    result.LateIds.SequenceEqual(new[]{"A"}) && result.MostUrgent == ("B",0d) &&
    result.UnknownIds.Count == 0, "deadline boundary, locked X");
Check(times.SequenceEqual(copy) && index.Find("D","B").SequenceEqual(new[]{"A","B","C"}), "unchanged inputs");
var empty = new BackhaulDepartureSlack(index,"B","D",now,times);
Check(empty.MostUrgent == null && empty.Slacks.Count + empty.UnknownIds.Count + empty.LateIds.Count == 0, "empty route");
var tie = new BackhaulDepartureSlack(index,"D","B",86399,
    new[]{("C",86405d,4d),("a",86400d,1d),("B",86404d,3d),("X",86400d,1d)});
Check(tie.MostUrgent == ("B",2d) && tie.UnknownIds.SequenceEqual(new[]{"A"}) &&
    tie.Slacks.SequenceEqual(new[]{("B",2d),("C",2d)}), "midnight, ordinal, tie, locked X with timing");
var none = new BackhaulDepartureSlack(index,"D","B",131,times);
Check(none.MostUrgent == null && none.LateIds.SequenceEqual(ids), "all late");
