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

var days = FuelDaySplit.Calculate(input);
foreach (var d in days) Console.WriteLine($"Day {d.Day}: {d.Litres} l, {d.Cost} PLN");
if (days.Count != 2 || days[0].Day != 0 || days[0].Litres != 2m || days[0].Cost != 12.50m
    || days[1].Day != 1 || days[1].Litres != 3m || days[1].Cost != 18.75m
    || days.Sum(d => d.Cost) != baseline.TotalCost) throw new Exception("midnight");

var extra = new FuelLedger.Receipt(Guid.NewGuid(), delivery, 0, 0.5m, 5.01m);
var same = FuelDaySplit.Calculate(new[] { Before(), extra });
if (same.Count != 1 || same[0].Day != 0 || same[0].Litres != 2.5m || same[0].Cost != 15.005m)
    throw new Exception("stored prices");
if (FuelDaySplit.Calculate(Array.Empty<FuelLedger.Receipt>()).Count != 0) throw new Exception("empty");
Console.WriteLine("PASS midnight, duplicate ID, cost conservation, second zero, mixed prices, empty");
