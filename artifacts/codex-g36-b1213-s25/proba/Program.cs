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
