using System;
using System.Collections.Generic;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE: A, P, 1 PLN za dostawe, ID 1..4 w kolejnosci zaplat.");
var clients = new Dictionary<string, string> { ["a"] = "A" };
Guid Id(int i) => new Guid(i, 0, 0, new byte[8]);
Dictionary<string, ClientUnlockEvidence> Map(int paid, int threshold)
{
    var snapshot = new DeliveryLedger.Snapshot(0m);
    for (int i = 1; i <= paid; i++)
        snapshot.Entries.Add(new DeliveryLedger.Delivery(Id(i), "a", 1m));
    return new() { ["A"] = new ClientUnlockEvidence(snapshot, clients, "A", threshold) };
}
var before = Map(2, 3);
var after = Map(4, 3);
var zero = Map(4, 0);
foreach (var entry in new[] { (2,3,before), (4,3,after), (4,0,zero) })
{
    var e = entry.Item3["A"];
    Console.WriteLine($"Baza paid={entry.Item1} threshold={entry.Item2} Remaining={e.Remaining} UnlockingDeliveryId={e.UnlockingDeliveryId?.ToString() ?? "-"}");
}
if (before["A"].Remaining != 1 || after["A"].Remaining != 0 ||
    after["A"].UnlockingDeliveryId != Id(3) || zero["A"].UnlockingDeliveryId != null)
    throw new Exception("Baza");
