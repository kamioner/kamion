using System;
using Game.Gameplay;
using static Game.Gameplay.FerryStandby;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;
using NUnit.Framework;

public class B2208Tests
{
    // WORKING_VALUE
    const Feature P = Feature.Pallets;
    static readonly Entry[] one = { new Entry("a", 10, 1000) };


    [Test]
    public void Blocked()
    {
        var result = Allocate(P, P, 10000, 10, 20, new[] { new Entry("c", 13, 1000), new Entry("b", 12, 5000), new Entry("a", 11, 6000) });
        Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
        Assert.That(result.Status, Is.EqualTo(State.Allocated));
        Assert.That(result.RemainingMm, Is.EqualTo(4000));
        Assert.That(result.AcceptedIds, Is.EqualTo(new[] { "a" }));
    }

    [Test]
    public void ExactOrdinalWindow()
    {
        var result = Allocate(P, P | Feature.Refrigeration, 10000, 10, 20, new[] { new Entry("a", 10, 4000), new Entry("Z", 10, 6000), new Entry("x", 9, 1), new Entry("y", 20, 0) });
        Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
        Assert.That(result.Status, Is.EqualTo(State.Allocated));
        Assert.That(result.RemainingMm, Is.EqualTo(0));
        Assert.That(result.AcceptedIds, Is.EqualTo(new[] { "Z", "a" }));
    }

    [Test]
    public void Empty()
    {
        var result = Allocate(P, P, 10000, 10, 20, Array.Empty<Entry>());
        Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
        Assert.That(result.Status, Is.EqualTo(State.Allocated));
        Assert.That(result.RemainingMm, Is.EqualTo(10000));
        Assert.That(result.AcceptedIds, Is.Empty);
    }

    [Test]
    public void Zero()
    {
        var result = Allocate(P, P, 0, 10, 20, one);
        Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
        Assert.That(result.Status, Is.EqualTo(State.Allocated));
        Assert.That(result.RemainingMm, Is.EqualTo(0));
        Assert.That(result.AcceptedIds, Is.Empty);
    }

    [Test]
    public void Unknown()
    {
        var result = Allocate(P, null, 10000, 10, 20, one);
        Assert.That(result.Fit, Is.EqualTo(Verdict.Unknown));
        Assert.That(result.Status, Is.EqualTo(State.NotEvaluated));
        Assert.That(result.RemainingMm, Is.Null);
        Assert.That(result.AcceptedIds, Is.Null);
    }

    [Test]
    public void None()
    {
        var result = Allocate(P, Feature.None, 10000, 10, 20, one);
        Assert.That(result.Fit, Is.EqualTo(Verdict.Incompatible));
        Assert.That(result.Status, Is.EqualTo(State.NotEvaluated));
        Assert.That(result.RemainingMm, Is.Null);
        Assert.That(result.AcceptedIds, Is.Null);
    }

    [Test]
    public void Complete()
    {
        var result = Allocate(P | Feature.Refrigeration, P | Feature.Refrigeration, 10000, 10, 20, one);
        Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
        Assert.That(result.Status, Is.EqualTo(State.Allocated));
        Assert.That(result.RemainingMm, Is.EqualTo(9000));
        Assert.That(result.AcceptedIds, Is.EqualTo(new[] { "a" }));
    }

    [Test]
    public void Missing()
    {
        var result = Allocate(P, P, null, 10, 20, one);
        Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
        Assert.That(result.Status, Is.EqualTo(State.MissingData));
        Assert.That(result.RemainingMm, Is.Null);
        Assert.That(result.AcceptedIds, Is.Null);
    }

    [Test]
    public void NoList()
    {
        var result = Allocate(P, P, 0, 10, 20, null);
        Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
        Assert.That(result.Status, Is.EqualTo(State.MissingData));
        Assert.That(result.RemainingMm, Is.Null);
        Assert.That(result.AcceptedIds, Is.Null);
    }

    [Test]
    public void BadWindow()
    {
        var result = Allocate(P, P, 0, 10, 10, one);
        Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
        Assert.That(result.Status, Is.EqualTo(State.InvalidData));
        Assert.That(result.RemainingMm, Is.Null);
        Assert.That(result.AcceptedIds, Is.Null);
    }

    [Test]
    public void Negative()
    {
        var result = Allocate(P, P, -1, 10, 20, one);
        Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
        Assert.That(result.Status, Is.EqualTo(State.InvalidData));
        Assert.That(result.RemainingMm, Is.Null);
        Assert.That(result.AcceptedIds, Is.Null);
    }

    [Test]
    public void BadLength()
    {
        var result = Allocate(P, P, 1, 10, 20, new[] { new Entry("a", 10, 0) });
        Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
        Assert.That(result.Status, Is.EqualTo(State.InvalidData));
        Assert.That(result.RemainingMm, Is.Null);
        Assert.That(result.AcceptedIds, Is.Null);
    }

    [Test]
    public void Duplicate()
    {
        var result = Allocate(P, P, 1, 10, 20, new[] { one[0], one[0] });
        Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
        Assert.That(result.Status, Is.EqualTo(State.InvalidData));
        Assert.That(result.RemainingMm, Is.Null);
        Assert.That(result.AcceptedIds, Is.Null);
    }

    [Test]
    public void OverflowSafe()
    {
        var result = Allocate(P, P, long.MaxValue, 0, long.MaxValue, new[] { new Entry("b", long.MaxValue - 1, long.MaxValue), new Entry("a", 0, 1) });
        Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
        Assert.That(result.Status, Is.EqualTo(State.Allocated));
        Assert.That(result.RemainingMm, Is.EqualTo(long.MaxValue - 1));
        Assert.That(result.AcceptedIds, Is.EqualTo(new[] { "a" }));
    }
}
