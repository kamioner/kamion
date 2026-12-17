using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.PickupForklift;
using NUnit.Framework;

// WORKING_VALUE: all scenario inputs and expected results.
public class B2309Tests
{
    private static Result CheckLines(params Line[] lines) => Plan(Feature.Pallets, 1, lines);

    [Test]
    public void GroupsBeforeRounding()
    {
        var lines = new[] { new Line("a", 4, 5), new Line("Z", 1, 3), new Line("Z", 1, 3) };
        var plan = Plan(Feature.Pallets, 3, lines);
        Assert.That(plan.State, Is.EqualTo(Status.Ready));
        Assert.That(plan.Trips, Is.EqualTo(3L));
        Assert.That(plan.Minutes, Is.EqualTo(13L));
        Assert.That(plan.Zones.Count, Is.EqualTo(2));
        Assert.That(plan.Zones[0].Id, Is.EqualTo("Z"));
        Assert.That(plan.Zones[0].Pallets, Is.EqualTo(2L));
        Assert.That(plan.Zones[0].Trips, Is.EqualTo(1L));
        Assert.That(plan.Zones[0].Minutes, Is.EqualTo(3L));
        Assert.That(plan.Zones[1].Id, Is.EqualTo("a"));
        Assert.That(plan.Zones[1].Trips, Is.EqualTo(2L));
        Assert.That(plan.Zones[1].Minutes, Is.EqualTo(10L));
        Assert.That(lines[0].ZoneId, Is.EqualTo("a"));
    }

    [Test]
    public void RequiresPallets()
    {
        var lines = new[] { new Line("A", 1, 2) };
        Assert.That(Plan(null, 1, lines).State, Is.EqualTo(Status.Unknown));
        Assert.That(Plan(Feature.None, 1, lines).State, Is.EqualTo(Status.Incompatible));
        Assert.That(Plan(Feature.Pallets, 1, lines).State, Is.EqualTo(Status.Ready));
    }

    [Test]
    public void ValidatesScenario()
    {
        var lines = new[] { new Line("A", 1, 2) };
        Assert.That(Plan(Feature.Pallets, 0, lines).State, Is.EqualTo(Status.Invalid));
        Assert.That(Plan(Feature.Pallets, null, lines).State, Is.EqualTo(Status.Unknown));
        Assert.That(Plan(Feature.Pallets, 1, null).Trips, Is.Null);
        Assert.That(CheckLines(new Line("A", null, 2)).State, Is.EqualTo(Status.Unknown));
        Assert.That(CheckLines(new Line("A", 1, null)).State, Is.EqualTo(Status.Unknown));
        Assert.That(CheckLines(new Line("A", -1, 2)).State, Is.EqualTo(Status.Invalid));
        Assert.That(CheckLines(new Line("A", 1, -2)).State, Is.EqualTo(Status.Invalid));
        Assert.That(CheckLines(new Line("A", 1, 2), new Line("A", 1, 3)).State, Is.EqualTo(Status.Invalid));
    }

    [Test]
    public void ZeroAndExactLoads()
    {
        var plan = Plan(Feature.Pallets, 3, new[] { new Line("A", 0, 5), new Line("B", 6, 0) });
        Assert.That(plan.Trips, Is.EqualTo(2L));
        Assert.That(plan.Minutes, Is.EqualTo(0L));
        Assert.That(plan.Zones[0].Trips, Is.EqualTo(0L));
        Assert.That(CheckLines().Trips, Is.EqualTo(0L));
    }

    [Test]
    public void ChecksArithmetic()
    {
        var big = new Line("A", long.MaxValue, 1);
        var extra = new Line("B", 1, 1);
        Assert.That(Plan(Feature.Pallets, long.MaxValue, new[] { big }).Trips, Is.EqualTo(1L));
        Assert.That(CheckLines(big, big).State, Is.EqualTo(Status.Overflow));
        Assert.That(CheckLines(big, extra).State, Is.EqualTo(Status.Overflow));
        Assert.That(CheckLines(new Line("A", 2, long.MaxValue)).State, Is.EqualTo(Status.Overflow));
        Assert.That(CheckLines(new Line("A", 1, long.MaxValue), extra).State, Is.EqualTo(Status.Overflow));
        Assert.That(CheckLines(big, extra).Minutes, Is.Null);
    }

}
