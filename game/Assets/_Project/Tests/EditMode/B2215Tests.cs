using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.FerryDaySplit.Voyage;
using S = Game.Gameplay.FerryDaySplit.Status;

// WORKING_VALUE
using NUnit.Framework;

public class B2215Tests
{
    [Test]
    public void Across()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 1440, new V[] { new V("A", 1410, 1470) });
        Assert.That(result.State, Is.EqualTo(S.Success));
        Assert.That(result.TotalMinutes, Is.EqualTo(30));
        Assert.That(result.ByVoyage, Is.EqualTo(new[] { ("A", 30) }));
    }

    [Test]
    public void Previous()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 0, new V[] { new V("A", 1410, 1470) });
        Assert.That(result.State, Is.EqualTo(S.Success));
        Assert.That(result.TotalMinutes, Is.EqualTo(30));
        Assert.That(result.ByVoyage, Is.EqualTo(new[] { ("A", 30) }));
    }

    [Test]
    public void Touch()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 1440, new V[] { new V("D", 2880, 2900), new V("B", 1440, 1460), new V("A", 1400, 1440), new V("C", 1460, 1490) });
        Assert.That(result.State, Is.EqualTo(S.Success));
        Assert.That(result.TotalMinutes, Is.EqualTo(50));
        Assert.That(result.ByVoyage, Is.EqualTo(new[] { ("A", 0), ("B", 20), ("C", 30), ("D", 0) }));
    }

    [Test]
    public void Conflict()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 1440, new V[] { new V("A", 1400, 1461), new V("B", 1460, 1490) });
        Assert.That(result.State, Is.EqualTo(S.Overlap));
        Assert.That(result.TotalMinutes, Is.Null);
        Assert.That(result.ByVoyage, Is.Empty);
    }

    [Test]
    public void Tie()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 0, new V[] { new V("b", 1, 3), new V("A", 1, 2) });
        Assert.That(result.State, Is.EqualTo(S.Overlap));
        Assert.That(result.TotalMinutes, Is.Null);
        Assert.That(result.ByVoyage, Is.Empty);
    }

    [Test]
    public void Outside()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 1440, new V[] { new V("A", 1, 3), new V("B", 2, 4) });
        Assert.That(result.State, Is.EqualTo(S.Overlap));
        Assert.That(result.TotalMinutes, Is.Null);
        Assert.That(result.ByVoyage, Is.Empty);
    }

    [Test]
    public void Full()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 1440, new V[] { new V("A", 0, long.MaxValue) });
        Assert.That(result.State, Is.EqualTo(S.Success));
        Assert.That(result.TotalMinutes, Is.EqualTo(1440));
        Assert.That(result.ByVoyage, Is.EqualTo(new[] { ("A", 1440) }));
    }

    [Test]
    public void Idle()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 0, new V[] {  });
        Assert.That(result.State, Is.EqualTo(S.Success));
        Assert.That(result.TotalMinutes, Is.EqualTo(0));
        Assert.That(result.ByVoyage, Is.Empty);
    }

    [Test]
    public void Missing()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 0, null);
        Assert.That(result.State, Is.EqualTo(S.MissingData));
        Assert.That(result.TotalMinutes, Is.Null);
        Assert.That(result.ByVoyage, Is.Empty);
    }

    [Test]
    public void NoDay()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, null, new V[] {  });
        Assert.That(result.State, Is.EqualTo(S.MissingData));
        Assert.That(result.TotalMinutes, Is.Null);
        Assert.That(result.ByVoyage, Is.Empty);
    }

    [Test]
    public void Unaligned()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 1, new V[] {  });
        Assert.That(result.State, Is.EqualTo(S.InvalidRange));
        Assert.That(result.TotalMinutes, Is.Null);
        Assert.That(result.ByVoyage, Is.Empty);
    }

    [Test]
    public void Overflow()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, long.MaxValue / 1440 * 1440, new V[] {  });
        Assert.That(result.State, Is.EqualTo(S.Overflow));
        Assert.That(result.TotalMinutes, Is.Null);
        Assert.That(result.ByVoyage, Is.Empty);
    }

    [Test]
    public void Negative()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 0, new V[] { new V("A", -1, 2) });
        Assert.That(result.State, Is.EqualTo(S.InvalidRange));
        Assert.That(result.TotalMinutes, Is.Null);
        Assert.That(result.ByVoyage, Is.Empty);
    }

    [Test]
    public void EmptyRange()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 0, new V[] { new V("A", 1, 1) });
        Assert.That(result.State, Is.EqualTo(S.InvalidRange));
        Assert.That(result.TotalMinutes, Is.Null);
        Assert.That(result.ByVoyage, Is.Empty);
    }

    [Test]
    public void Reverse()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 0, new V[] { new V("A", 2, 1) });
        Assert.That(result.State, Is.EqualTo(S.InvalidRange));
        Assert.That(result.TotalMinutes, Is.Null);
        Assert.That(result.ByVoyage, Is.Empty);
    }

    [Test]
    public void Duplicate()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.Pallets, 0, new V[] { new V("A", 1, 2), new V("A", 2, 3) });
        Assert.That(result.State, Is.EqualTo(S.InvalidId));
        Assert.That(result.TotalMinutes, Is.Null);
        Assert.That(result.ByVoyage, Is.Empty);
    }

    [Test]
    public void Unknown()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, null, 0, new V[] { new V("A", 1, 2) });
        Assert.That(result.State, Is.EqualTo(S.Unknown));
        Assert.That(result.TotalMinutes, Is.Null);
        Assert.That(result.ByVoyage, Is.Empty);
    }

    [Test]
    public void None()
    {
        var result = FerryDaySplit.Calculate(F.Pallets, F.None, 0, new V[] { new V("A", 1, 2) });
        Assert.That(result.State, Is.EqualTo(S.Incompatible));
        Assert.That(result.TotalMinutes, Is.Null);
        Assert.That(result.ByVoyage, Is.Empty);
    }
}
