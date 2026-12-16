using System;
using System.Linq;
using Game.Gameplay;

// WORKING_VALUE, PLN
static TripNetSummary Trip(decimal? payment)
{
    var id = Guid.NewGuid();
    var ledger = new DeliveryLedger.Snapshot(0m);
    ledger.Entries.Add(new DeliveryLedger.Delivery(id, "sample", payment));
    return new TripNetSummary(DeliveryReceipt.Find(ledger, id), new FuelLedger.Snapshot(new()));
}

static void Check(decimal start, params decimal?[] payments)
{
    var trips = payments.Select(Trip).ToArray();
    string List(decimal?[] values) => string.Join(",", values.Select(v => v?.ToString() ?? "null"));
    Console.WriteLine($"WORKING_VALUE PLN start={start} payments=[{List(payments)}] Profit=[{List(trips.Select(t => t.Profit).ToArray())}]");
}

Check(-6, 2, 4, 1);
Check(-6, 2, null, 5);
