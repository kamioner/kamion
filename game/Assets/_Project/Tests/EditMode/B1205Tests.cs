using System;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;

public sealed class B1205Tests
{
    readonly Guid delivery = Guid.NewGuid();

    // WORKING_VALUE. Construct real receipts in memory without touching a profile.
    FuelLedger.Receipt Receipt(Guid id, long seconds, decimal litres, decimal price) =>
        (FuelLedger.Receipt)Activator.CreateInstance(typeof(FuelLedger.Receipt),
            BindingFlags.Instance | BindingFlags.NonPublic, null,
            new object[] { id, delivery, seconds, litres, price }, null);

    [Test]
    public void MidnightStartsNextDayAndRepeatedReceiptCountsOnce()
    {
        var id = Guid.NewGuid();
        var days = FuelDaySplit.Calculate(new[]
        {
            Receipt(Guid.NewGuid(), 86400, 3m, 6.25m),
            Receipt(id, 86399, 2m, 6.25m),
            Receipt(id, 86399, 2m, 6.25m)
        });

        Assert.That(days.Count, Is.EqualTo(2));
        Assert.That(days[0].Day, Is.EqualTo(0L));
        Assert.That(days[0].Litres, Is.EqualTo(2m));
        Assert.That(days[0].Cost, Is.EqualTo(12.50m));
        Assert.That(days[1].Day, Is.EqualTo(1L));
        Assert.That(days[1].Litres, Is.EqualTo(3m));
        Assert.That(days[1].Cost, Is.EqualTo(18.75m));
        Assert.That(days[0].Cost + days[1].Cost, Is.EqualTo(31.25m));
    }

    [Test]
    public void DayZeroAddsOriginalCostsWithoutRounding()
    {
        var days = FuelDaySplit.Calculate(new[]
        {
            Receipt(Guid.NewGuid(), 86399, 2m, 6.25m),
            Receipt(Guid.NewGuid(), 0, 0.5m, 5.01m)
        });

        Assert.That(days.Count, Is.EqualTo(1));
        Assert.That(days[0].Day, Is.Zero);
        Assert.That(days[0].Litres, Is.EqualTo(2.5m));
        Assert.That(days[0].Cost, Is.EqualTo(15.005m));
    }

    [Test]
    public void EmptyLedgerHasNoDays()
    {
        Assert.That(FuelDaySplit.Calculate(Array.Empty<FuelLedger.Receipt>()), Is.Empty);
    }
}
