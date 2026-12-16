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
