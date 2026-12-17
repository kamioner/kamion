using Game.Gameplay;
using W = Game.Gameplay.GrainTicket.Weighing;
using Outcome = Game.Gameplay.GrainTicket.Outcome;
using NUnit.Framework;

public class B2709Tests
{
    // WORKING_VALUE: synthetic tickets, minutes and kg.
    const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
    static W Ticket(string id, long minute, long kg = 12000, string rig = "R",
        string trip = "K", string point = "P") => new W(id, rig, trip, point, minute, kg);
    static readonly W Gross = Ticket("G", 10, 38000);

    [Test]
    public void FirstMatching()
    {
        var result = GrainTicket.Match(Bulk, Gross, new[] { Ticket("late", 30),
            Ticket("other", 11, trip: "Q"),
            Ticket("rig", 12, rig: "r"),
            Ticket("point", 13, point: "p"),
            Ticket("a", 20),
            Ticket("Z", 20, 12500) });
        Assert.That(result.Status, Is.EqualTo(Outcome.Matched));
        Assert.That(result.NetKg, Is.EqualTo(25500L));
        Assert.That(result.GrossId, Is.EqualTo("G"));
        Assert.That(result.TareId, Is.EqualTo("Z"));
    }

    [Test]
    public void TooHeavy()
    {
        var result = GrainTicket.Match(Bulk, Gross, new[] { Ticket("T", 11, 38001),
            Ticket("later", 12) });
        Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
        Assert.That(result.NetKg, Is.EqualTo(null));
        Assert.That(result.GrossId, Is.EqualTo(null));
        Assert.That(result.TareId, Is.EqualTo(null));
    }

    [Test]
    public void StrictlyLater()
    {
        var result = GrainTicket.Match(Bulk, Gross, new[] { Ticket("old", 9),
            Ticket("same", 10),
            Ticket("other", 11, trip: "Q") });
        Assert.That(result.Status, Is.EqualTo(Outcome.NoMatch));
        Assert.That(result.NetKg, Is.EqualTo(null));
        Assert.That(result.GrossId, Is.EqualTo(null));
        Assert.That(result.TareId, Is.EqualTo(null));
    }

    [Test]
    public void Empty()
    {
        var result = GrainTicket.Match(Bulk, Gross, new W[0]);
        Assert.That(result.Status, Is.EqualTo(Outcome.NoMatch));
        Assert.That(result.NetKg, Is.EqualTo(null));
        Assert.That(result.GrossId, Is.EqualTo(null));
        Assert.That(result.TareId, Is.EqualTo(null));
    }

    [Test]
    public void Missing()
    {
        var result = GrainTicket.Match(Bulk, Gross, null);
        Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
        Assert.That(result.NetKg, Is.EqualTo(null));
        Assert.That(result.GrossId, Is.EqualTo(null));
        Assert.That(result.TareId, Is.EqualTo(null));
    }

    [Test]
    public void Negative()
    {
        var result = GrainTicket.Match(Bulk, Gross, new[] { Ticket("T", 11, -1) });
        Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
        Assert.That(result.NetKg, Is.EqualTo(null));
        Assert.That(result.GrossId, Is.EqualTo(null));
        Assert.That(result.TareId, Is.EqualTo(null));
    }

    [Test]
    public void Duplicate()
    {
        var result = GrainTicket.Match(Bulk, Gross, new[] { Ticket("G", 11) });
        Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
        Assert.That(result.NetKg, Is.EqualTo(null));
        Assert.That(result.GrossId, Is.EqualTo(null));
        Assert.That(result.TareId, Is.EqualTo(null));
    }

    [Test]
    public void Blank()
    {
        var result = GrainTicket.Match(Bulk, Gross, new[] { Ticket(" ", 11) });
        Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
        Assert.That(result.NetKg, Is.EqualTo(null));
        Assert.That(result.GrossId, Is.EqualTo(null));
        Assert.That(result.TareId, Is.EqualTo(null));
    }

    [Test]
    public void Equal()
    {
        var result = GrainTicket.Match(Bulk, Gross, new[] { Ticket("T", 11, 38000) });
        Assert.That(result.Status, Is.EqualTo(Outcome.Matched));
        Assert.That(result.NetKg, Is.EqualTo(0L));
        Assert.That(result.GrossId, Is.EqualTo("G"));
        Assert.That(result.TareId, Is.EqualTo("T"));
    }

    [Test]
    public void Limits()
    {
        var result = GrainTicket.Match(Bulk,
            Ticket("G", long.MaxValue - 1, long.MaxValue), new[] { Ticket("T", long.MaxValue, 0) });
        Assert.That(result.Status, Is.EqualTo(Outcome.Matched));
        Assert.That(result.NetKg, Is.EqualTo(long.MaxValue));
        Assert.That(result.GrossId, Is.EqualTo("G"));
        Assert.That(result.TareId, Is.EqualTo("T"));
    }

    [Test]
    public void Undeclared()
    {
        var result = GrainTicket.Match(null, Gross, null);
        Assert.That(result.Status, Is.EqualTo(Outcome.Unknown));
        Assert.That(result.NetKg, Is.EqualTo(null));
        Assert.That(result.GrossId, Is.EqualTo(null));
        Assert.That(result.TareId, Is.EqualTo(null));
    }

    [Test]
    public void ExplicitNone()
    {
        var result = GrainTicket.Match(CargoFit.Feature.None, Gross, null);
        Assert.That(result.Status, Is.EqualTo(Outcome.Incompatible));
        Assert.That(result.NetKg, Is.EqualTo(null));
        Assert.That(result.GrossId, Is.EqualTo(null));
        Assert.That(result.TareId, Is.EqualTo(null));
    }
}
