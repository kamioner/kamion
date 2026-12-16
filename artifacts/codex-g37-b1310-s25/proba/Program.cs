using System;
using System.IO;
using System.Linq;
using Game.Gameplay;

var dir = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString()));
var ledger = new DeliveryLedger(Path.Combine(dir.FullName, "test.bin"));
var ids = new[] { "A", "B", "A", "A" }.Select(route => ledger.Accept(route, 0m)).ToArray();
Console.WriteLine("WORKING_VALUE");
foreach (bool paid in new[] { false, true })
{
    if (paid && ledger.ConfirmUnload(ids[0], 0m) != DeliveryLedger.Result.Paid)
        throw new Exception("payment");
    var snapshot = ledger.Read().Deliveries;
    var byId = snapshot.ToDictionary(d => d.Id);
    Console.WriteLine("ledger: " + string.Join(",", snapshot.Select(d => Array.IndexOf(ids, d.Id) + 1)));
    for (int i = 0; i < ids.Length; i++)
    {
        var current = byId[ids[i]];
        int j = i - 1;
        while (j >= 0 && byId[ids[j]].DefinitionId != current.DefinitionId) j--;
        Guid? previous = j < 0 ? null : ids[j];
        int? gap = j < 0 ? null : i - j - 1;
        Console.WriteLine($"{current.Id} {current.DefinitionId} {current.Payment?.ToString() ?? "-"} PLN => {previous?.ToString() ?? "-"} {gap?.ToString() ?? "-"}");
    }
}
