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

void Check(string name, IReadOnlyList<ClientMilestoneChange> result, int expected = 0)
{
    if (result.Count != expected || (expected == 1 &&
        (result[0].ClientId != "A" || result[0].UnlockingDeliveryId != Id(3))))
        throw new Exception(name);
    Console.WriteLine($"PASS {name}: {result.Count}" +
        (expected == 1 ? $" {result[0].ClientId} {result[0].UnlockingDeliveryId}" : ""));
}
Check("2->4", ClientMilestoneChange.Compare("P",3,before,"P",3,after), 1);
Check("new", ClientMilestoneChange.Compare("P",3,new Dictionary<string, ClientUnlockEvidence>(),"P",3,after));
Check("zero", ClientMilestoneChange.Compare("P",0,Map(2,0),"P",0,zero));
Check("repeat", ClientMilestoneChange.Compare("P",3,after,"P",3,Map(4,3)));
Check("profile", ClientMilestoneChange.Compare("P",3,before,"p",3,after));
Check("threshold", ClientMilestoneChange.Compare("P",3,before,"P",2,Map(4,2)));
Check("below", ClientMilestoneChange.Compare("P",3,Map(1,3),"P",3,before));
Check("reverse", ClientMilestoneChange.Compare("P",3,after,"P",3,before));
