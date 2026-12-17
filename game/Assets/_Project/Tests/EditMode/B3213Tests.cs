using Game.Gameplay;
using static Game.Gameplay.StageTourStrike;
using NUnit.Framework;

// WORKING_VALUE
public class B3213Tests
{
    private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

    [Test]
    public void TruckAfterStrike()
    {
        var result = Plan("A", Pallets, 100, 105, 15, 125, 10, 135);
        Assert.That(result.Status, Is.EqualTo(Outcome.Success));
        Assert.That(result.Schedule, Is.EqualTo((120L, 125L, 135L, 0L, 0L)));
    }

    [Test]
    public void EarlyTruckMissesDeadline()
    {
        var result = Plan("A", Pallets, 105, 100, 15, 110, 10, 127);
        Assert.That(result.Status, Is.EqualTo(Outcome.Infeasible));
        Assert.That(result.Schedule, Is.EqualTo((120L, 120L, 130L, 10L, 3L)));
    }

    [Test]
    public void ArrivalAtReady()
    {
        var result = Plan("A", Pallets, 100, 100, 0, 100, 0, 101);
        Assert.That(result.Status, Is.EqualTo(Outcome.Success));
        Assert.That(result.Schedule, Is.EqualTo((100L, 100L, 100L, 0L, 0L)));
    }

    [Test]
    public void MissingDeclaration()
    {
        var result = Plan("A", null, 100, 105, 15, 125, 10, 135);
        Assert.That(result.Status, Is.EqualTo(Outcome.Unknown));
        Assert.That(result.Schedule, Is.Null);
    }

    [Test]
    public void NoPallets()
    {
        var result = Plan("A", CargoFit.Feature.None, 100, 105, 15, 125, 10, 135);
        Assert.That(result.Status, Is.EqualTo(Outcome.Incompatible));
        Assert.That(result.Schedule, Is.Null);
    }

    [Test]
    public void BlankId()
    {
        var result = Plan(" ", Pallets, 100, 105, 15, 125, 10, 135);
        Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
        Assert.That(result.Schedule, Is.Null);
    }

    [Test]
    public void NegativeStrike()
    {
        var result = Plan("A", Pallets, 100, 105, -1, 125, 10, 135);
        Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
        Assert.That(result.Schedule, Is.Null);
    }

    [Test]
    public void NegativeLoad()
    {
        var result = Plan("A", Pallets, 100, 105, 15, 125, -1, 135);
        Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
        Assert.That(result.Schedule, Is.Null);
    }

    [Test]
    public void StrikeOverflow()
    {
        var result = Plan("A", Pallets, long.MaxValue, 0, 1, 0, 0, 0);
        Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
        Assert.That(result.Schedule, Is.Null);
    }

    [Test]
    public void LoadOverflow()
    {
        var result = Plan("A", Pallets, 0, 0, 0, long.MaxValue, 1, 0);
        Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
        Assert.That(result.Schedule, Is.Null);
    }
}
