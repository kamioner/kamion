using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;

public sealed class B922Tests
{
    // Ledger snapshots have internal constructors. Keep the fixture entirely in memory.
    const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
    static T Create<T>(params object[] args) =>
        (T)Activator.CreateInstance(typeof(T), Internal, null, args, null);

    static TripNetSummary Trip(decimal? payment, decimal litres, decimal price)
    {
        var id = Guid.NewGuid();
        var ledger = Create<DeliveryLedger.Snapshot>(0m);
        var entries = typeof(DeliveryLedger.Snapshot).GetField("Entries", Internal);
        ((List<DeliveryLedger.Delivery>)entries.GetValue(ledger))
            .Add(Create<DeliveryLedger.Delivery>(id, "sample", payment));
        var costs = new List<FuelLedger.Receipt>();
        if (litres > 0)
            costs.Add(Create<FuelLedger.Receipt>(Guid.NewGuid(), id, 0L, litres, price));
        return new TripNetSummary(DeliveryReceipt.Find(ledger, id), Create<FuelLedger.Snapshot>(costs));
    }

    [Test]
    public void PaidNetOverActiveTimeByClientAndProfile()
    {
        // WORKING_VALUE: sample payments, volumes and intervals. Use packaged settings.
        var price = EconomySettings.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())).FuelPricePerLitre;
        var p = Guid.NewGuid();
        var q = Guid.NewGuid();
        var report = new ClientDrivingEarnings(p);
        var first = Trip(20m, 1.25m, price);
        var loss = Trip(10m, 2m, price);
        Assert.Less(loss.Profit.Value, 0m);
        report.Add(p, "A", first, 2400, 600);
        report.Add(p, "A", loss, 5400, 0);
        report.Add(p, "B", Trip(9m, 0m, price), 3600, 0);
        report.Add(p, "C", Trip(12m, 0m, price), 900, 900);
        report.Add(p, "A", Trip(null, 0m, price), 3600, 0);
        report.Add(q, "A", Trip(100m, 0m, price), 3600, 0);

        Assert.AreEqual(3, report.Clients.Count);
        void Check(string client, decimal net, long seconds, decimal? rate)
        {
            var row = report.Clients[client];
            TestContext.WriteLine($"{client} net={row.NetPln} PLN driving={row.DrivingSeconds} s PLN/h={row.PlnPerHour}");
            Assert.AreEqual(net, row.NetPln);
            Assert.AreEqual(seconds, row.DrivingSeconds);
            Assert.AreEqual(rate, row.PlnPerHour);
        }
        decimal expected = 30m - 3.25m * price;
        Check("A", expected, 7200, expected / 2m);
        Check("B", 9m, 3600, 9m);
        Check("C", 12m, 0, null);
    }
}
