using Game.Gameplay;
using static Game.Gameplay.NurseryMist;
using static Game.Gameplay.CargoFit.Feature;
using NUnit.Framework;

public class B2809Tests
{
    // WORKING_VALUE
    static readonly Stop early = new Stop("A", 120, 125, 130, 5);
    static readonly Stop late = new Stop("B", 126, 128, 150, 5);

    [Test]
    public void ExactDeadline()
    {
        var result = NurseryMist.Select(Pallets, 100, 30, new[] { late, early });
        Assert.AreEqual(Status.Selected, result.Outcome);
        Assert.AreEqual("A", result.StopId);
        Assert.AreEqual(125L, result.Start);
        Assert.AreEqual(130L, result.Finish);
    }

    [Test]
    public void WaitingTooLong()
    {
        var result = NurseryMist.Select(Pallets, 100, 30, new[] { late });
        Assert.AreEqual(Status.NoSolution, result.Outcome);
        Assert.AreEqual(null, result.StopId);
        Assert.AreEqual(null, result.Start);
        Assert.AreEqual(null, result.Finish);
    }

    [Test]
    public void LatestArrival()
    {
        var result = NurseryMist.Select(Pallets, 100, 40, new[] { late, early });
        Assert.AreEqual(Status.Selected, result.Outcome);
        Assert.AreEqual("B", result.StopId);
        Assert.AreEqual(128L, result.Start);
        Assert.AreEqual(133L, result.Finish);
    }

    [Test]
    public void ArrivalBeforeWaiting()
    {
        var result = NurseryMist.Select(Pallets, 100, 40, new[] { early, new Stop("C", 121, 100, 140, 1) });
        Assert.AreEqual(Status.Selected, result.Outcome);
        Assert.AreEqual("C", result.StopId);
        Assert.AreEqual(121L, result.Start);
        Assert.AreEqual(122L, result.Finish);
    }

    [Test]
    public void Ordinal()
    {
        var result = NurseryMist.Select(Pallets, 100, 40, new[] { new Stop("a", 120, 100, 140, 1), early });
        Assert.AreEqual(Status.Selected, result.Outcome);
        Assert.AreEqual("A", result.StopId);
        Assert.AreEqual(125L, result.Start);
        Assert.AreEqual(130L, result.Finish);
    }

    [Test]
    public void ReverseOrdinal()
    {
        var result = NurseryMist.Select(Pallets, 100, 40, new[] { early, new Stop("a", 120, 100, 140, 1) });
        Assert.AreEqual(Status.Selected, result.Outcome);
        Assert.AreEqual("A", result.StopId);
        Assert.AreEqual(125L, result.Start);
        Assert.AreEqual(130L, result.Finish);
    }

    [Test]
    public void Closed()
    {
        var result = NurseryMist.Select(Pallets, 100, 40, new[] { new Stop("C", 120, 100, 124, 5) });
        Assert.AreEqual(Status.NoSolution, result.Outcome);
        Assert.AreEqual(null, result.StopId);
        Assert.AreEqual(null, result.Start);
        Assert.AreEqual(null, result.Finish);
    }

    [Test]
    public void Empty()
    {
        var result = NurseryMist.Select(Pallets, 100, 30, new Stop[0]);
        Assert.AreEqual(Status.NoSolution, result.Outcome);
        Assert.AreEqual(null, result.StopId);
        Assert.AreEqual(null, result.Start);
        Assert.AreEqual(null, result.Finish);
    }

    [Test]
    public void BadWindow()
    {
        var result = NurseryMist.Select(Pallets, 100, 30, new[] { early, new Stop("C", 120, 120, 120, 1) });
        Assert.AreEqual(Status.InvalidInput, result.Outcome);
        Assert.AreEqual(null, result.StopId);
        Assert.AreEqual(null, result.Start);
        Assert.AreEqual(null, result.Finish);
    }

    [Test]
    public void DeadlineOverflow()
    {
        var result = NurseryMist.Select(Pallets, long.MaxValue, 1, new Stop[0]);
        Assert.AreEqual(Status.InvalidInput, result.Outcome);
        Assert.AreEqual(null, result.StopId);
        Assert.AreEqual(null, result.Start);
        Assert.AreEqual(null, result.Finish);
    }

    [Test]
    public void FinishOverflow()
    {
        var result = NurseryMist.Select(Pallets, 0, long.MaxValue, new[] { new Stop("C", long.MaxValue - 1, 0, long.MaxValue, 2) });
        Assert.AreEqual(Status.InvalidInput, result.Outcome);
        Assert.AreEqual(null, result.StopId);
        Assert.AreEqual(null, result.Start);
        Assert.AreEqual(null, result.Finish);
    }

    [Test]
    public void MissingDeclaration()
    {
        var result = NurseryMist.Select(null, -1, 0, null);
        Assert.AreEqual(Status.Unknown, result.Outcome);
        Assert.AreEqual(null, result.StopId);
        Assert.AreEqual(null, result.Start);
        Assert.AreEqual(null, result.Finish);
    }

    [Test]
    public void EmptyDeclaration()
    {
        var result = NurseryMist.Select(None, -1, 0, null);
        Assert.AreEqual(Status.Incompatible, result.Outcome);
        Assert.AreEqual(null, result.StopId);
        Assert.AreEqual(null, result.Start);
        Assert.AreEqual(null, result.Finish);
    }

    [Test]
    public void InvalidRoute()
    {
        var result = NurseryMist.Select(Pallets, -1, 0, null);
        Assert.AreEqual(Status.InvalidInput, result.Outcome);
        Assert.AreEqual(null, result.StopId);
        Assert.AreEqual(null, result.Start);
        Assert.AreEqual(null, result.Finish);
    }
}
