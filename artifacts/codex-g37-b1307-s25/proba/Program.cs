using System;
using System.Linq;
using Game.Gameplay;
using Receipt = Game.Gameplay.FuelLedger.Receipt;

Guid Id(int i) => new Guid(i, 0, 0, new byte[8]);
var a = Id(10);
var b = Id(11);
var rows = new[] {
    new Receipt(Id(1), a, 42, 3m, 6.25m),
    new Receipt(Id(2), b, 42, 2m, 6.25m),
    new Receipt(Id(3), a, 43, 1m, 6.25m),
    new Receipt(Id(4), a, 42, 5m, 6.25m)
};
var snapshot = new FuelLedger.Snapshot(rows.ToList());
Console.WriteLine("WORKING_VALUE");
foreach (var r in snapshot.Costs)
    Console.WriteLine($"{r.ReceiptId} {r.DeliveryId} {r.SimulationSeconds}s {r.Litres}L x {r.PricePerLitre} = {r.Cost} PLN");
Console.WriteLine($"Snapshot: {snapshot.Costs.Count}, {snapshot.TotalCost} PLN");
if (snapshot.TotalCost != 68.75m) throw new Exception();

var copy = rows.ToArray();
var group = RefuelSplitAudit.Calculate(rows).Single();
if (group.DeliveryId != a || group.SimulationSeconds != 42 || group.Litres != 8m ||
    group.Cost != 50m || !group.ReceiptIds.SequenceEqual(new[]{Id(1), Id(4)}) ||
    !rows.SequenceEqual(copy)) throw new Exception("group or mutation");
Console.WriteLine($"Audit: {group.DeliveryId} {group.SimulationSeconds}s {group.Litres}L {group.Cost} PLN");
if (RefuelSplitAudit.Calculate(Array.Empty<Receipt>()).Count != 0 ||
    RefuelSplitAudit.Calculate(new[]{rows[0], rows[0]}).Count != 0) throw new Exception("empty or duplicate");
var mixed = new[]{rows[0], rows[1], rows[0], new Receipt(Id(5), b, 42, 0.1m, 6.27m), rows[3]};
var groups = RefuelSplitAudit.Calculate(mixed);
if (groups.Count != 2 || groups[0].DeliveryId != a || groups[0].Cost != 50m ||
    groups[1].DeliveryId != b || groups[1].Cost != 13.127m) throw new Exception("order or price");
Console.WriteLine("PASS empty, duplicate, order, decimal, no mutation");
