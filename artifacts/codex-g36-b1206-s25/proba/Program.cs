using System;
using System.Collections.Generic;
using Game.Gameplay;

var receipts = new List<FuelLedger.Receipt>();
decimal[] costs = { 4, 6, 2, 8 };
decimal[] totals = { 4, 10, 12, 20 };
Console.WriteLine("WORKING_VALUE | limit 10 PLN | Snapshot.TotalCost");
for (int i = 0; i < costs.Length; i++)
{
    var id = Guid.Parse($"00000000-0000-0000-0000-{i+1:D12}");
    var receipt = new FuelLedger.Receipt(id, Guid.NewGuid(), i, costs[i]/2m, 2m);
    receipts.Add(receipt);
    decimal total = new FuelLedger.Snapshot(receipts).TotalCost;
    Console.WriteLine($"{id} cost={receipt.Cost} total={total}");
    if (total != totals[i]) throw new Exception("TotalCost");
}
