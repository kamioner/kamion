using System;
using System.Linq;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE | region A | Label = indeks");
foreach (var (trace, index, count) in new[] {
    ("AABCBA",5,2), ("AA",-1,0), ("XABACDA",3,1), ("ABA",2,1),
    ("ABBC",-1,0), ("BCB",-1,0), ("AaA",2,1), ("",-1,0) })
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
    var span = RegionReturnSpan.Find(receipt.Visits, "A");
    if ((span?.ReturnIndex ?? -1) != index || (span?.DistinctRegionCount ?? 0) != count)
        throw new Exception($"FAIL [{trace}]");
    Console.WriteLine(span.HasValue
        ? $"PASS indeks={span.Value.ReturnIndex}, różne={span.Value.DistinctRegionCount}"
        : "PASS brak powrotu");
}
