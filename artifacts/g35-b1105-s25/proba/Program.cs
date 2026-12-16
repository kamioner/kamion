using Game.Gameplay;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

Console.WriteLine("WORKING_VALUE: paid day/id, 1 PLN per event, midnight day 11");
var entries = new[] { (0, 4), (4, 3), (6, 2), (10, 1) };
var events = entries.Select(e => new CashEvent(new Guid(e.Item2, 0, 0, new byte[8]), TimeSpan.FromDays(e.Item1), 1m)).ToArray();
Console.WriteLine(string.Join(", ", entries));
var paid = events.Select(e => e.Id).ToHashSet();
var report = DeliveryAfterGap.Find(CompanyDaySeries.Project(0, 0m, events, TimeSpan.FromDays(11)), paid);
var empty = DeliveryAfterGap.Find(Array.Empty<CompanyDaySeries.Day>(), paid);
Check("base", report, "3/3,2/1,1/3");
Check("empty base", empty, "");

static void Check(string name, IEnumerable<DeliveryAfterGap> rows, string expected)
{
    var actual = string.Join(",", rows.Select(r => $"{r.DeliveryId.ToByteArray()[0]}/{r.GapDays}"));
    Console.WriteLine($"{name} [id/gap] = [{actual}]");
    if (actual != expected) throw new Exception(name);
}

Check("longest", LongestBreakReturn.Find(report), "3/3,1/3");
Check("empty", LongestBreakReturn.Find(empty), "");
Check("later maximum and duplicate", LongestBreakReturn.Find(new[] { report[1], report[2], report[2], report[0] }), "1/3,3/3");
Console.WriteLine("PASS");
