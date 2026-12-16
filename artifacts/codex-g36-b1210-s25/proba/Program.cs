using System;
using System.Linq;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE | region A | Label = indeks");
foreach (var trace in new[] { "AABCBA", "AA", "XABACDA", "ABA", "ABBC", "BCB", "AaA", "" })
{
    var snapshot = new DeliveryLedger.Snapshot(0m);
    var id = Guid.NewGuid();
    snapshot.Entries.Add(new DeliveryLedger.Delivery(id, "kurs", 0m));
    var receipt = DeliveryReceipt.Find(snapshot, id);
    if (trace.Length > 0)
        receipt = receipt.WithRoute(Guid.NewGuid(), trace.Select((c,i) =>
            new DeliveryReceipt.Visit(c.ToString(), i.ToString())));
    var runs = ReceiptRegionRuns.Build(receipt);
    Console.WriteLine($"[{trace}] odcinki: " + string.Join(", ", runs.Select(r =>
        $"{r.RegionId}[{r.FirstIndex}-{r.LastIndex}]")));
}
