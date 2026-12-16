using System;
using System.Linq;
using Game.Gameplay;
using Visit = Game.Gameplay.DeliveryReceipt.Visit;

var id = Guid.NewGuid();
var snapshot = new DeliveryLedger.Snapshot(0);
snapshot.Entries.Add(new DeliveryLedger.Delivery(id, "kurs", 0));
var paid = DeliveryReceipt.Find(snapshot, id);
Console.WriteLine("WORKING_VALUE");
Check(new[] { new Visit("A","Start"), new Visit("A","Most"), new Visit("B","Port"), new Visit("A","Meta") },
    "A[0-1] Start/Most, B[2-2] Port/Port, A[3-3] Meta/Meta");
Check(new[] { new Visit("A","Plac"), new Visit("B","Plac") }, "A[0-0] Plac/Plac, B[1-1] Plac/Plac");
Check(Array.Empty<Visit>(), "");

void Check(Visit[] input, string expected)
{
    var receipt = input.Length == 0 ? paid : paid.WithRoute(Guid.NewGuid(), input);
    var before = string.Join(", ", receipt.Visits.Select((v,i) => $"{i}:{v.RegionId}/{v.Label}"));
    Console.WriteLine($"Visits ({input.Length}) [{before}]");
    var runs = ReceiptRegionRuns.Build(receipt);
    var actual = string.Join(", ", runs.Select(r =>
        $"{r.RegionId}[{r.FirstIndex}-{r.LastIndex}] {r.FirstLabel}/{r.LastLabel}"));
    if (actual != expected || !receipt.Visits.SequenceEqual(input))
        throw new Exception($"Expected [{expected}], got [{actual}] or visits changed");
    Console.WriteLine($"PASS ({runs.Count}) [{actual}]");
}
