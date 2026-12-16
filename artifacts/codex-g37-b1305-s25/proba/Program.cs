using System;
using System.Linq;
using Game.Gameplay;
using D = Game.Gameplay.DeliveryLedger.Delivery;
using R = Game.Gameplay.FuelLedger.Receipt;

Guid Id(int i) => new Guid(i, 0, 0, new byte[8]);
R Buy(int id, int trip, decimal cost) => new R(Id(id), Id(trip), 0, cost / 2m, 2m);
var trips = new D[] { new D(Id(1), "A", null), new D(Id(2), "A", 0m), new D(Id(3), "A", null) };
var fuel = new[] { Buy(11,1,4), Buy(12,1,6), Buy(13,2,9), Buy(14,4,2) };
Console.WriteLine("WORKING_VALUE PLN");
foreach (var d in trips) Console.WriteLine($"{d.Id} payment={d.Payment?.ToString() ?? "null"}");
foreach (var r in fuel) Console.WriteLine($"{r.DeliveryId} cost={r.Cost}");
var baseline = new FuelLedger.Snapshot(fuel.ToList()).TotalCost;
Console.WriteLine($"TotalCost={baseline}");
if (baseline != 21m) throw new Exception("TotalCost");

var beforeTrips = trips.ToArray();
var beforeFuel = fuel.ToArray();
var result = new FuelExposureOpen(trips, fuel);
Console.WriteLine($"Open={result.OpenCost} Unmatched={result.UnmatchedCost}");
foreach (var entry in result.OpenDeliveries) Console.WriteLine($"{entry.DeliveryId} open={entry.Cost}");
if (result.OpenCost != 10m || result.UnmatchedCost != 2m ||
    !result.OpenDeliveries.Select(e => (e.DeliveryId, e.Cost)).SequenceEqual(new[] { (Id(1),10m), (Id(3),0m) }))
    throw new Exception("Open deliveries");
if (!trips.SequenceEqual(beforeTrips) || !fuel.SequenceEqual(beforeFuel)) throw new Exception("Mutation");
var empty = new FuelExposureOpen(Array.Empty<D>(), Array.Empty<R>());
if (empty.OpenCost != 0 || empty.UnmatchedCost != 0 || empty.OpenDeliveries.Count != 0)
    throw new Exception("Empty");
var tie = new FuelExposureOpen(new[] { trips[2], trips[0] },
    new[] { Buy(15,1,0.3m), Buy(16,3,0.1m), Buy(17,3,0.2m) });
if (tie.OpenCost != 0.6m || !tie.OpenDeliveries.Select(e => (e.DeliveryId,e.Cost))
    .SequenceEqual(new[] { (Id(3),0.3m), (Id(1),0.3m) })) throw new Exception("Tie");
Console.WriteLine("PASS: split, zero payment, no purchases, unchanged inputs, empty, decimal tie in delivery order");
