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
}
