using System;
using System.Linq;
using Game.Gameplay;
using Receipt = Game.Gameplay.FuelLedger.Receipt;

Guid Id(int i) => new Guid(i, 0, 0, new byte[8]);
Receipt R(int i, long time) => new Receipt(Id(i), Id(4), time, 1m, 1m);
var input = new[] { R(3,90), R(1,10), R(2,90), R(3,90) };
Console.WriteLine("WORKING_VALUE ID/time, delivery=4, litres=1, price=1");
foreach (var n in new[]{3,4})
{
    var receipts = input.Take(n).ToArray();
    var snapshot = new FuelLedger.Snapshot(receipts.ToList());
    Console.WriteLine("FuelLedger.Snapshot.Costs " + string.Join(", ",
        snapshot.Costs.Select(r => $"{r.ReceiptId:N}/{r.SimulationSeconds}")));
    var rows = RefuelInterval.Calculate(snapshot.Costs);
    Console.WriteLine("ID/gap " + string.Join(", ", rows.Select(r =>
        $"{r.ReceiptId:N}/{r.SecondsSincePrevious?.ToString() ?? "brak"}")));
    if (!rows.Select(r => r.ReceiptId).SequenceEqual(new[]{Id(1), Id(2), Id(3)}) ||
        !rows.Select(r => r.SecondsSincePrevious).SequenceEqual(new long?[]{null,80,0}) ||
        !receipts.SequenceEqual(snapshot.Costs)) throw new Exception("Sequence");
}
if (RefuelInterval.Calculate(Array.Empty<Receipt>()).Count != 0) throw new Exception("Empty");
try
{
    RefuelInterval.Calculate(new[]{R(1,10), R(1,11)});
    throw new Exception("Conflict");
}
catch (ArgumentException) {}
Console.WriteLine("PASS order, intervals, replay, unchanged input, empty, conflict");
