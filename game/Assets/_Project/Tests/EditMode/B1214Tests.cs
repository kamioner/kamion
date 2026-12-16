using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;
using State = Game.Gameplay.BreakEvenSequence.Status;

public sealed class B1214Tests
{
    // WORKING_VALUE. Construct internal snapshots in memory without touching a profile.
    const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
    static T Create<T>(params object[] args) =>
        (T)Activator.CreateInstance(typeof(T), Internal, null, args, null);

    static TripNetSummary Trip(decimal? net)
    {
        var id = Guid.NewGuid();
        var ledger = Create<DeliveryLedger.Snapshot>(0m);
        var entries = typeof(DeliveryLedger.Snapshot).GetField("Entries", Internal);
        ((List<DeliveryLedger.Delivery>)entries.GetValue(ledger))
            .Add(Create<DeliveryLedger.Delivery>(id, "sample", net < 0 ? 0m : net));
        var costs = new List<FuelLedger.Receipt>();
        if (net < 0)
            costs.Add(Create<FuelLedger.Receipt>(Guid.NewGuid(), id, 0L, 1m, -net.Value));
        return new TripNetSummary(DeliveryReceipt.Find(ledger, id), Create<FuelLedger.Snapshot>(costs));
    }

    static void Check(State expected, int? number, decimal start, params decimal?[] net)
    {
        var result = BreakEvenSequence.Evaluate(start, Array.ConvertAll(net, Trip));
        Assert.AreEqual(expected, result.State);
        Assert.AreEqual(number, result.TripNumber);
    }

    [Test] public void ExactZero() => Check(State.Recovered, 2, -6, 2, 4, 1);
    [Test] public void PendingBeforeRecovery() => Check(State.Uncertain, null, -6, 2, null, 5);
    [Test] public void PendingAfterRecovery() => Check(State.Recovered, 1, -6, 7, null);
    [Test] public void NoDisplayRounding() => Check(State.NotReached, null, -6, 2, 3.999m);
    [Test] public void FuelLossDelaysRecovery() => Check(State.Recovered, 3, -6, -2, 6, 2);
    [Test] public void EmptyShift() => Check(State.NotReached, null, -6);
    [Test] public void NoOpeningLoss() => Check(State.NoInitialLoss, null, 0, null, 1);
}
