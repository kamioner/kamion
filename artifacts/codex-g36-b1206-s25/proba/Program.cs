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

var hit = RefuelBudgetLimit.FindFirstExcess(receipts, 10m);
if (hit != (receipts[2].ReceiptId, 2m)) throw new Exception("crossing");
Console.WriteLine($"PASS ReceiptId={hit.Value.ReceiptId} excess={hit.Value.ExcessPln} PLN");
if (RefuelBudgetLimit.FindFirstExcess(receipts.GetRange(0, 2), 10m) != null)
    throw new Exception("equality");
var empty = Array.Empty<FuelLedger.Receipt>();
if (RefuelBudgetLimit.FindFirstExcess(empty, 0m) != null) throw new Exception("empty");
var first = new FuelLedger.Receipt(Guid.NewGuid(), Guid.NewGuid(), 0L, 0.005m, 2m);
if (RefuelBudgetLimit.FindFirstExcess(new[] { first }, 0m) != (first.ReceiptId, 0.01m))
    throw new Exception("grosz");
Console.WriteLine("PASS equality, empty, zero limit + 0.01 PLN");
try
{
    RefuelBudgetLimit.FindFirstExcess(empty, -0.01m);
    throw new Exception("negative limit accepted");
}
catch (ArgumentOutOfRangeException e) when (e.ParamName == "limitPln")
{
    Console.WriteLine("PASS negative limit rejected");
}
