using System;
using System.Linq;
using Game.Gameplay;

var delivery = Guid.NewGuid();
var first = Guid.NewGuid();
FuelLedger.Receipt Before() => new(first, delivery, 86399, 2m, 6.25m);
var after = new FuelLedger.Receipt(Guid.NewGuid(), delivery, 86400, 3m, 6.25m);
var input = new[] { after, Before(), Before() };
Console.WriteLine("WORKING_VALUE B(86400,3), A(86399,2), A(86399,2) @ 6.25 PLN/l");
var baseline = new FuelLedger.Snapshot(input.DistinctBy(r => r.ReceiptId).ToList());
Console.WriteLine($"Snapshot: {baseline.Costs.Sum(r => r.Litres)} l, {baseline.TotalCost} PLN");
if (baseline.TotalCost != 31.25m || baseline.Costs.Sum(r => r.Litres) != 5m) throw new Exception();
