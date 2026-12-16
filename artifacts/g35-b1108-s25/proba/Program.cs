using System;
using System.Collections.Generic;
using System.Linq;
using Game.Gameplay;
using Row = Game.Gameplay.DeliveryLedger.Delivery;

Console.WriteLine("WORKING_VALUE");
var snapshot = new DeliveryLedger.Snapshot(0m);
foreach (string name in new[] { "C", "B", "A" })
    snapshot.Entries.Add(new Row(Guid.NewGuid(), name, 1m));
var filter = new OrphanFilter("p", new PaidClients(snapshot, new Dictionary<string, string>()));
var full = filter.Rows;
filter.Select("A");
Check(filter.Rows.Concat(filter.Rows).ToArray(), "p", 1, 2);
filter.Clear();
Check(filter.Rows, "p", 3, 0);
Check(new[] { full[0], new Row(Guid.NewGuid(), "D", 1m) }, "p", null, null);
Check(full, "P", null, null);
filter.Select("X");
Check(filter.Rows, "p", 0, 3);

void Check(IReadOnlyList<Row> rows, string profile, int? visible, int? hidden)
{
    string Names(IReadOnlyList<Row> list) => string.Join(",", list.Select(r => r.DefinitionId));
    Console.Write($"p[{Names(full)}] / {profile}[{Names(rows)}] ");
    try
    {
        var count = new OrphanFilterCount(filter.ProfileId, full, profile, rows);
        if (count.Visible != visible || count.Hidden != hidden)
            throw new Exception($"Unexpected counts {count.Visible}/{count.Hidden}");
        Console.WriteLine($"PASS {count.Visible}/{count.Hidden}");
    }
    catch (ArgumentException e) when (visible == null &&
        e.ParamName == (profile == filter.ProfileId ? "visible" : "visibleProfileId"))
    {
        Console.WriteLine($"PASS odrzucono ({e.ParamName})");
    }
}
