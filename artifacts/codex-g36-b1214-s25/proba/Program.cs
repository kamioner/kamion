using System;
using System.Linq;
using Game.Gameplay;
using State = Game.Gameplay.BreakEvenSequence.Status;

// WORKING_VALUE, PLN. Negative samples use a fuel receipt to produce a loss.
static TripNetSummary Trip(decimal? net)
{
    var id = Guid.NewGuid();
    var ledger = new DeliveryLedger.Snapshot(0m);
    ledger.Entries.Add(new DeliveryLedger.Delivery(id, "sample", net < 0 ? 0m : net));
    var costs = new System.Collections.Generic.List<FuelLedger.Receipt>();
    if (net < 0) costs.Add(new FuelLedger.Receipt(Guid.NewGuid(), id, 0L, 1m, -net.Value));
    return new TripNetSummary(DeliveryReceipt.Find(ledger, id), new FuelLedger.Snapshot(costs));
}

static void Check(State expected, int? number, decimal start, params decimal?[] net)
{
    var trips = net.Select(Trip).ToArray();
    var profits = trips.Select(t => t.Profit).ToArray();
    var result = BreakEvenSequence.Evaluate(start, trips);
    var values = string.Join(",", profits.Select(v => v?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "null"));
    Console.WriteLine($"WORKING_VALUE PLN start={start} Profit=[{values}] {result.State} trip={result.TripNumber?.ToString() ?? "null"}");
    if (!profits.SequenceEqual(net) || result != (expected, number)) throw new Exception("Unexpected result");
}

Check(State.Recovered, 2, -6, 2, 4, 1);
Check(State.Uncertain, null, -6, 2, null, 5);
Check(State.Recovered, 1, -6, 7, null);
Check(State.NotReached, null, -6, 2, 3.999m);
Check(State.Recovered, 3, -6, -2, 6, 2);
Check(State.NotReached, null, -6);
Check(State.NoInitialLoss, null, 0, null, 1);
Console.WriteLine("PASS");
