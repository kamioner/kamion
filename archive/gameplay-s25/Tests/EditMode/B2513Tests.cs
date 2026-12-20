using Game.Gameplay;
using static Game.Gameplay.QuarryTicket;
using NUnit.Framework;

public class B2513Tests
{
    // WORKING_VALUE: all scenario IDs and masses.
    static Entry I(string id, long kg = 1000) => new Entry("T", id, Stage.Issue, kg);
    static Entry R(string id, long kg = 1000) => new Entry("T", id, Stage.Receipt, kg);

    [Test]
    public void Success()
    {
        var result = QuarryTicket.Check(CargoFit.Feature.LooseBulk, "T", new Entry[] { R("a", 500), I("Z"), I("a", 500), R("Z"), I("Z"), R("Z"), I("B"), R("B", 900), new Entry("other", "Z", Stage.Issue, 1) });
        Assert.AreEqual(Status.Confirmed, result.Status);
        Assert.AreEqual(1500, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] { "Z", "a" }, result.Numbers);
    }

    [Test]
    public void LateConflict()
    {
        var result = QuarryTicket.Check(CargoFit.Feature.LooseBulk, "T", new Entry[] { I("A"), R("A"), R("A", 999), R("A"), I("B", 500), R("B", 500) });
        Assert.AreEqual(Status.Confirmed, result.Status);
        Assert.AreEqual(500, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] { "B" }, result.Numbers);
    }

    [Test]
    public void ConflictFirst()
    {
        var result = QuarryTicket.Check(CargoFit.Feature.LooseBulk, "T", new Entry[] { I("A", 999), R("A"), I("A") });
        Assert.AreEqual(Status.NoMatch, result.Status);
        Assert.AreEqual(0, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] {  }, result.Numbers);
    }

    [Test]
    public void SeparateTrips()
    {
        var result = QuarryTicket.Check(CargoFit.Feature.LooseBulk, "T", new Entry[] { I("A"), new Entry("other", "A", Stage.Receipt, 1000) });
        Assert.AreEqual(Status.NoMatch, result.Status);
        Assert.AreEqual(0, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] {  }, result.Numbers);
    }

    [Test]
    public void Empty()
    {
        var result = QuarryTicket.Check(CargoFit.Feature.LooseBulk, "T", new Entry[] {  });
        Assert.AreEqual(Status.NoMatch, result.Status);
        Assert.AreEqual(0, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] {  }, result.Numbers);
    }

    [Test]
    public void BadKg()
    {
        var result = QuarryTicket.Check(CargoFit.Feature.LooseBulk, "T", new Entry[] { I("A"), R("A"), I("B", 0) });
        Assert.AreEqual(Status.InvalidInput, result.Status);
        Assert.AreEqual(0, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] {  }, result.Numbers);
    }

    [Test]
    public void BadNumber()
    {
        var result = QuarryTicket.Check(CargoFit.Feature.LooseBulk, "T", new Entry[] { I(" ") });
        Assert.AreEqual(Status.InvalidInput, result.Status);
        Assert.AreEqual(0, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] {  }, result.Numbers);
    }

    [Test]
    public void BadStage()
    {
        var result = QuarryTicket.Check(CargoFit.Feature.LooseBulk, "T", new Entry[] { new Entry("T", "A", (Stage)9, 1) });
        Assert.AreEqual(Status.InvalidInput, result.Status);
        Assert.AreEqual(0, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] {  }, result.Numbers);
    }

    [Test]
    public void Overflow()
    {
        var result = QuarryTicket.Check(CargoFit.Feature.LooseBulk, "T", new Entry[] { I("A", long.MaxValue), R("A", long.MaxValue), I("B"), R("B") });
        Assert.AreEqual(Status.InvalidInput, result.Status);
        Assert.AreEqual(0, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] {  }, result.Numbers);
    }

    [Test]
    public void Limit()
    {
        var result = QuarryTicket.Check(CargoFit.Feature.LooseBulk, "T", new Entry[] { I("A", long.MaxValue), R("A", long.MaxValue) });
        Assert.AreEqual(Status.Confirmed, result.Status);
        Assert.AreEqual(long.MaxValue, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] { "A" }, result.Numbers);
    }

    [Test]
    public void Unknown()
    {
        var result = QuarryTicket.Check(null, "T", new Entry[] { I("A"), R("A") });
        Assert.AreEqual(Status.Unknown, result.Status);
        Assert.AreEqual(0, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] {  }, result.Numbers);
    }

    [Test]
    public void None()
    {
        var result = QuarryTicket.Check(CargoFit.Feature.None, "T", new Entry[] { I("A"), R("A") });
        Assert.AreEqual(Status.Incompatible, result.Status);
        Assert.AreEqual(0, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] {  }, result.Numbers);
    }

    [Test]
    public void NullEntries()
    {
        var result = QuarryTicket.Check(CargoFit.Feature.LooseBulk, "T", null);
        Assert.AreEqual(Status.InvalidInput, result.Status);
        Assert.AreEqual(0, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] {  }, result.Numbers);
    }

    [Test]
    public void BadTrip()
    {
        var result = QuarryTicket.Check(CargoFit.Feature.LooseBulk, " ", new Entry[] { I("A") });
        Assert.AreEqual(Status.InvalidInput, result.Status);
        Assert.AreEqual(0, result.ConfirmedKg);
        CollectionAssert.AreEqual(new string[] {  }, result.Numbers);
    }
}
