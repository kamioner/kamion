using Status = Game.Gameplay.BackhaulClosingWindow.Status;
using System;
using System.Linq;
using Game.Gameplay;

var offers = new[] { ("Z","D","B",true), ("X","D","B",false), ("A","D","B",true), ("z","D","B",true) };
var index = new BackhaulIndex(offers);
foreach (int duration in new[] {20,21})
{
    Console.WriteLine($"WORKING_VALUE D->B Z,A=[100,120], X locked, z missing, arrival=90 duration={duration}");
    var ids = index.Find("D","B");
    Console.WriteLine($"Find={string.Join(",",ids)} empty={index.Find("B","D").Count}");
    Check(ids.SequenceEqual(new[]{"Z","A","z"}) && index.Find("B","D").Count == 0);
    var windows = new[]{ ("A",100L,120L), ("X",100L,120L), ("Z",100L,120L) };
    var before = windows.ToArray();
    var rows = BackhaulClosingWindow.Evaluate(index,"D","B",90,duration,windows);
    Check(rows.Select(r => r.OfferId).SequenceEqual(new[]{"Z","A","z"}));
    foreach (var r in rows)
        Console.WriteLine($"{r.OfferId} {r.Decision} wait={r.WaitSeconds} start={r.Start} end={r.End}");
    foreach (var r in rows.Take(2))
        Check(r.Start == 100 && r.End == 100 + duration && r.WaitSeconds == 10 &&
            r.Decision == (duration == 20 ? Status.Fits : Status.TooLate));
    var missing = rows[2];
    Check(missing.Decision == Status.MissingWindow && missing.Start == null &&
        missing.End == null && missing.WaitSeconds == null);
    Check(BackhaulClosingWindow.Evaluate(index,"B","D",90,duration,windows).Count == 0);
    Check(windows.SequenceEqual(before) && index.Find("D","B").SequenceEqual(new[]{"Z","A","z"}));
}
var midnight = BackhaulClosingWindow.Evaluate(index,"D","B",86395,10,new[]{("Z",86390L,86405L)})[0];
Check(midnight.Start == 86395 && midnight.End == 86405 && midnight.WaitSeconds == 0 && midnight.Decision == Status.Fits);
Console.WriteLine($"WORKING_VALUE Z [86390,86405] arrival=86395 duration=10 {midnight.Decision} wait={midnight.WaitSeconds} start={midnight.Start} end={midnight.End}");
Console.WriteLine("PASS");

static void Check(bool ok)
{
    if (!ok) throw new Exception("Assertion failed");
}

