using System;
using System.IO;
using System.Linq;
using Game.Gameplay;

var dir = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString()));
var ledger = new DeliveryLedger(Path.Combine(dir.FullName, "test.bin"));
var ids = new[] { "A", "B", "A", "A" }.Select(route => ledger.Accept(route, 0m)).ToArray();
Console.WriteLine("WORKING_VALUE");
var original = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "../../../../przed.log"))
    .Skip(2).Take(4).Select(line => Guid.Parse(line.Split(' ')[0])).ToArray();
if (RouteRepeatDistance.Calculate(Array.Empty<Guid>(),
    new System.Collections.Generic.Dictionary<Guid, DeliveryLedger.Delivery>()).Length != 0)
    throw new Exception("empty");
Console.WriteLine("empty PASS");
foreach (bool paid in new[] { false, true })
{
    if (paid && ledger.ConfirmUnload(ids[0], 0m) != DeliveryLedger.Result.Paid)
        throw new Exception("payment");
    var snapshot = ledger.Read().Deliveries;
    var byId = snapshot.ToDictionary(d => d.Id);
    Console.WriteLine("ledger: " + string.Join(",", snapshot.Select(d => Array.IndexOf(ids, d.Id) + 1)));
    Check(ids, byId);
    var replay = ids.Select((id, i) => new DeliveryLedger.Delivery(original[i],
        byId[id].DefinitionId, byId[id].Payment)).ToDictionary(d => d.Id);
    Check(original, replay);
}

static void Check(Guid[] ids, System.Collections.Generic.Dictionary<Guid, DeliveryLedger.Delivery> byId)
{
    var before = ids.ToArray();
    var entries = byId.ToArray();
    var actual = RouteRepeatDistance.Calculate(ids, byId);
    if (!ids.SequenceEqual(before) || !byId.SequenceEqual(entries) || actual.Length != ids.Length)
        throw new Exception("mutation or length");
    for (int i = 0; i < ids.Length; i++)
    {
        var current = byId[ids[i]];
        int j = i - 1;
        while (j >= 0 && byId[ids[j]].DefinitionId != current.DefinitionId) j--;
        Guid? previous = j < 0 ? null : ids[j];
        int? gap = j < 0 ? null : i - j - 1;
        var row = actual[i];
        if (row.DeliveryId != current.Id || row.PreviousId != previous || row.InterveningCount != gap)
            throw new Exception($"row {i}");
        Console.WriteLine($"{row.DeliveryId} {current.DefinitionId} {current.Payment?.ToString() ?? "-"} PLN => {row.PreviousId?.ToString() ?? "-"} {row.InterveningCount?.ToString() ?? "-"}");
    }
}

Console.WriteLine("PASS");
