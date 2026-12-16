using System;
using System.Linq;
using Game.Gameplay;

var mixed = new DeliveryLedger.Snapshot(0m);
Guid Id(int i) => new Guid(i, 0, 0, new byte[8]);
mixed.Entries.Add(new DeliveryLedger.Delivery(Id(1), "A", null));
mixed.Entries.Add(new DeliveryLedger.Delivery(Id(2), "B", 0m));
mixed.Entries.Add(new DeliveryLedger.Delivery(Id(3), "A", null));
var empty = new DeliveryLedger.Snapshot(0m);
Console.WriteLine("WORKING_VALUE");
foreach (var snapshot in new[] { mixed, empty })
{
    Console.WriteLine("Snapshot.Deliveries = [" + string.Join(", ", snapshot.Deliveries.Select(
        d => $"{d.DefinitionId}/{d.Id}/{d.Payment?.ToString() ?? "null"}")) + "]");
}
var before = mixed.Deliveries.ToArray();
var groups = PendingByRoute.Build(mixed);
if (groups.Count != 1 || groups.Contains("B") || !groups["A"].SequenceEqual(new[] { Id(1), Id(3) })
    || !mixed.Deliveries.SequenceEqual(before)) throw new Exception("A/B/A");
Console.WriteLine($"PASS A = [{string.Join(", ", groups["A"])}], B poza wynikiem, migawka bez zmian");
if (PendingByRoute.Build(empty).Count != 0) throw new Exception("Pusta księga");
Console.WriteLine("PASS pusta księga = []");
var distinct = new DeliveryLedger.Snapshot(0m);
distinct.Entries.Add(before[0]);
distinct.Entries.Add(new DeliveryLedger.Delivery(Id(2), "a", null));
distinct.Entries.Add(before[2]);
var routes = PendingByRoute.Build(distinct);
if (routes.Count != 2 || !routes["A"].SequenceEqual(new[] { Id(1), Id(3) })
    || routes["a"].Single() != Id(2)) throw new Exception("A/a/A");
Console.WriteLine("PASS A/a/A => A [1,3], a [2]");
