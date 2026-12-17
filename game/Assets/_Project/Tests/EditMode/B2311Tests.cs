using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PickupLatest;

public class B2311Tests
{
    // WORKING_VALUE — synthetic minutes and IDs for acceptance tests.
    private const CargoFit.Feature P = CargoFit.Feature.Pallets;
    private static Stop[] Instant => new[] { new Stop("X", 0, 0, 1, 0) };
    private static Stop[] Route(long close, long open = 0) => new[]
    {
        new Stop("Z", 10, 0, 200, 15),
        new Stop("A", 25, open, close, 10)
    };

    [Test]
    public void Normal()
    {
        var result = Calculate(P, Route(200), 20, 200, 5);
        Assert.That(result.Outcome, Is.EqualTo(Status.Feasible));
        Assert.That(result.Departure, Is.EqualTo(115));
    }

    [Test]
    public void EarlierClose()
    {
        var result = Calculate(P, Route(150), 20, 200, 5);
        Assert.That(result.Outcome, Is.EqualTo(Status.Feasible));
        Assert.That(result.Departure, Is.EqualTo(90));
    }

    [Test]
    public void TooShort()
    {
        var result = Calculate(P, Route(149, 140), 20, 200, 5);
        Assert.That(result.Outcome, Is.EqualTo(Status.Infeasible));
        Assert.That(result.Departure, Is.Null);
    }

    [Test]
    public void ExactWindow()
    {
        var result = Calculate(P, Route(150, 140), 20, 200, 5);
        Assert.That(result.Outcome, Is.EqualTo(Status.Feasible));
        Assert.That(result.Departure, Is.EqualTo(90));
    }

    [Test]
    public void MissingDeclaration()
    {
        var result = Calculate(null, null, null, null, null);
        Assert.That(result.Outcome, Is.EqualTo(Status.Unknown));
        Assert.That(result.Departure, Is.Null);
    }

    [Test]
    public void NoEquipment()
    {
        var result = Calculate(CargoFit.Feature.None, Route(200), 20, 200, 5);
        Assert.That(result.Outcome, Is.EqualTo(Status.Incompatible));
        Assert.That(result.Departure, Is.Null);
    }

    [Test]
    public void MissingDrive()
    {
        var result = Calculate(P, Route(200), null, 200, 5);
        Assert.That(result.Outcome, Is.EqualTo(Status.Unknown));
        Assert.That(result.Departure, Is.Null);
    }

    [Test]
    public void Negative()
    {
        var result = Calculate(P, Route(200), -1, 200, 5);
        Assert.That(result.Outcome, Is.EqualTo(Status.Invalid));
        Assert.That(result.Departure, Is.Null);
    }

    [Test]
    public void BadWindow()
    {
        var result = Calculate(P, Route(130, 140), 20, 200, 5);
        Assert.That(result.Outcome, Is.EqualTo(Status.Invalid));
        Assert.That(result.Departure, Is.Null);
    }

    [Test]
    public void Zero()
    {
        var result = Calculate(P, Instant, 0, 0, 0);
        Assert.That(result.Outcome, Is.EqualTo(Status.Feasible));
        Assert.That(result.Departure, Is.EqualTo(0));
    }

    [Test]
    public void ExcludedClose()
    {
        var result = Calculate(P, Instant, 0, 1, 0);
        Assert.That(result.Outcome, Is.EqualTo(Status.Feasible));
        Assert.That(result.Departure, Is.EqualTo(0));
    }

    [Test]
    public void OverflowGuard()
    {
        var result = Calculate(P, Instant, long.MaxValue, 0, long.MaxValue);
        Assert.That(result.Outcome, Is.EqualTo(Status.Infeasible));
        Assert.That(result.Departure, Is.Null);
    }

    [Test]
    public void MaxMinute()
    {
        var result = Calculate(P, new[] { new Stop("X", 0, 0, long.MaxValue, 1) }, 0, long.MaxValue, 0);
        Assert.That(result.Outcome, Is.EqualTo(Status.Feasible));
        Assert.That(result.Departure, Is.EqualTo(long.MaxValue - 1));
    }
}
