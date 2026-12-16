using System;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;
using Receipt = Game.Gameplay.FuelLedger.Receipt;

public sealed class B1307Tests
{
    // WORKING_VALUE. Use the internal constructor without writing a profile.
    static Receipt Make(Guid delivery, long seconds, decimal litres, decimal price = 6.25m) =>
        (Receipt)Activator.CreateInstance(typeof(Receipt), BindingFlags.Instance | BindingFlags.NonPublic,
            null, new object[] { Guid.NewGuid(), delivery, seconds, litres, price }, null);

    [Test]
    public void SeparatesDeliveriesAndSecondsWithoutChangingInput()
    {
        var a = Guid.NewGuid();
        var rows = new[] { Make(a, 42, 3m), Make(Guid.NewGuid(), 42, 2m),
            Make(a, 43, 1m), Make(a, 42, 5m) };
        var original = (Receipt[])rows.Clone();
        var groups = RefuelSplitAudit.Calculate(rows);
        Assert.That(rows, Is.EqualTo(original));
        Assert.That(groups.Count, Is.EqualTo(1));
        var group = groups[0];
        Assert.That(group.DeliveryId, Is.EqualTo(a));
        Assert.That(group.SimulationSeconds, Is.EqualTo(42L));
        Assert.That(group.ReceiptIds, Is.EqualTo(new[] { rows[0].ReceiptId, rows[3].ReceiptId }));
        Assert.That(group.Litres, Is.EqualTo(8m));
        Assert.That(group.Cost, Is.EqualTo(50m));
    }

    [Test]
    public void EmptyAndRepeatedSingleReceiptYieldNoGroups()
    {
        var row = Make(Guid.NewGuid(), 42, 3m);
        Assert.That(RefuelSplitAudit.Calculate(Array.Empty<Receipt>()), Is.Empty);
        Assert.That(RefuelSplitAudit.Calculate(new[] { row, row }), Is.Empty);
    }

    [Test]
    public void FirstOccurrenceOrdersGroupsAndEachReceiptContributesOnce()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var first = Make(a, 42, 3m);
        var groups = RefuelSplitAudit.Calculate(new[] { first, Make(b, 42, 2m), first,
            Make(b, 42, 0.1m, 6.27m), Make(a, 42, 5m) });
        Assert.That(groups.Count, Is.EqualTo(2));
        Assert.That(groups[0].DeliveryId, Is.EqualTo(a));
        Assert.That(groups[0].Cost, Is.EqualTo(50m));
        Assert.That(groups[1].DeliveryId, Is.EqualTo(b));
        Assert.That(groups[1].Cost, Is.EqualTo(13.127m));
    }
}
