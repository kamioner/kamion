using System;
using System.Collections.Generic;
using System.Linq;
using Game.Gameplay;

// WORKING_VALUE
var before = new DeliveryLedger.Snapshot(0m);
var after = new DeliveryLedger.Snapshot(0m);
foreach (string key in new[] { "A", "B", "C" })
{
    var delivery = new DeliveryLedger.Delivery(new Guid(key[0], 0, 0, new byte[8]), key, null);
    before.Entries.Add(delivery);
    if (key != "A") after.Entries.Add(delivery);
    Console.WriteLine($"{key} = {delivery.Id}");
}
var first = UnassignedTrips.Find(before, new Dictionary<string, string>());
var last = UnassignedTrips.Find(after, new Dictionary<string, string> { ["B"] = "west", ["C"] = " " });
var removed = first.Select(x => x.TripId).Except(last.Select(x => x.TripId)).ToArray();
Console.WriteLine($"Przed ABC, mapa pusta: {string.Join(", ", first)}");
Console.WriteLine($"Po BC, B=west C=spacja: {string.Join(", ", last)}");
Console.WriteLine($"Zniknęły z raportu: {string.Join(", ", removed)}");
var ids = before.Deliveries.Select(x => x.Id).ToArray();
var remaining = after.Deliveries.Select(x => x.Id).ToArray();
if (!removed.SequenceEqual(ids.Take(2))) throw new Exception("Baza");
