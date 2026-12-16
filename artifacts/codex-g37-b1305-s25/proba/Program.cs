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
