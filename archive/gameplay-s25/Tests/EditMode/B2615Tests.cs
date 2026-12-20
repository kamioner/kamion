using Game.Gameplay;
using Line = Game.Gameplay.DairyDeposit.Line;
using Status = Game.Gameplay.DairyDeposit.Status;
using NUnit.Framework;

// WORKING_VALUE
public class B2615Tests
{
    const CargoFit.Feature Full = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

    [Test]
    public void Success()
    {
        var lines = new Line[] { new Line("A", 4, 3, 2, 125), new Line("B", 2, 1, 1, 80) };
        var result = DairyDeposit.Calculate(Full, lines);
        Assert.IsTrue(result.Outcome == Status.Success);
        Assert.IsTrue(result.TotalGrosze == 785);
        Assert.IsTrue(result.Units["A"] == 5);
        Assert.IsTrue(result.Units["B"] == 2);
    }

    [Test]
    public void Unknown()
    {
        var lines = (Line[])null;
        var result = DairyDeposit.Calculate(null, lines);
        Assert.IsTrue(result.Outcome == Status.Unknown);
        Assert.IsTrue(result.TotalGrosze == null);
        Assert.IsTrue(result.Units == null);
    }

    [Test]
    public void PalletsOnly()
    {
        var lines = (Line[])null;
        var result = DairyDeposit.Calculate(CargoFit.Feature.Pallets, lines);
        Assert.IsTrue(result.Outcome == Status.Incompatible);
        Assert.IsTrue(result.TotalGrosze == null);
        Assert.IsTrue(result.Units == null);
    }

    [Test]
    public void Excess()
    {
        var lines = new Line[] { new Line("A", 1, 1, 3, 125), new Line("B", 5, 0, 0, 80) };
        var result = DairyDeposit.Calculate(Full, lines);
        Assert.IsTrue(result.Outcome == Status.ExcessReturns);
        Assert.IsTrue(result.TotalGrosze == null);
        Assert.IsTrue(result.Units == null);
    }

    [Test]
    public void NullLines()
    {
        var lines = (Line[])null;
        var result = DairyDeposit.Calculate(Full, lines);
        Assert.IsTrue(result.Outcome == Status.InvalidInput);
        Assert.IsTrue(result.TotalGrosze == null);
        Assert.IsTrue(result.Units == null);
    }

    [Test]
    public void EmptyLines()
    {
        var lines = new Line[] {  };
        var result = DairyDeposit.Calculate(Full, lines);
        Assert.IsTrue(result.Outcome == Status.InvalidInput);
        Assert.IsTrue(result.TotalGrosze == null);
        Assert.IsTrue(result.Units == null);
    }

    [Test]
    public void MissingId()
    {
        var lines = new Line[] { default(Line) };
        var result = DairyDeposit.Calculate(Full, lines);
        Assert.IsTrue(result.Outcome == Status.InvalidInput);
        Assert.IsTrue(result.TotalGrosze == null);
        Assert.IsTrue(result.Units == null);
    }

    [Test]
    public void NegativeOpening()
    {
        var lines = new Line[] { new Line("A", -1, 0, 0, 1) };
        var result = DairyDeposit.Calculate(Full, lines);
        Assert.IsTrue(result.Outcome == Status.InvalidInput);
        Assert.IsTrue(result.TotalGrosze == null);
        Assert.IsTrue(result.Units == null);
    }

    [Test]
    public void NegativeRate()
    {
        var lines = new Line[] { new Line("A", 1, 0, 0, -1) };
        var result = DairyDeposit.Calculate(Full, lines);
        Assert.IsTrue(result.Outcome == Status.InvalidInput);
        Assert.IsTrue(result.TotalGrosze == null);
        Assert.IsTrue(result.Units == null);
    }

    [Test]
    public void DuplicateId()
    {
        var lines = new Line[] { new Line("A", 1, 0, 0, 1), new Line("A", 1, 0, 0, 1) };
        var result = DairyDeposit.Calculate(Full, lines);
        Assert.IsTrue(result.Outcome == Status.InvalidInput);
        Assert.IsTrue(result.TotalGrosze == null);
        Assert.IsTrue(result.Units == null);
    }

    [Test]
    public void UnitsOverflow()
    {
        var lines = new Line[] { new Line("A", long.MaxValue, 1, 0, 1) };
        var result = DairyDeposit.Calculate(Full, lines);
        Assert.IsTrue(result.Outcome == Status.InvalidInput);
        Assert.IsTrue(result.TotalGrosze == null);
        Assert.IsTrue(result.Units == null);
    }

    [Test]
    public void ProductOverflow()
    {
        var lines = new Line[] { new Line("A", long.MaxValue, 0, 0, 2) };
        var result = DairyDeposit.Calculate(Full, lines);
        Assert.IsTrue(result.Outcome == Status.InvalidInput);
        Assert.IsTrue(result.TotalGrosze == null);
        Assert.IsTrue(result.Units == null);
    }

    [Test]
    public void TotalOverflow()
    {
        var lines = new Line[] { new Line("A", long.MaxValue, 0, 0, 1), new Line("B", 1, 0, 0, 1) };
        var result = DairyDeposit.Calculate(Full, lines);
        Assert.IsTrue(result.Outcome == Status.InvalidInput);
        Assert.IsTrue(result.TotalGrosze == null);
        Assert.IsTrue(result.Units == null);
    }

    [Test]
    public void Limit()
    {
        var lines = new Line[] { new Line("A", long.MaxValue, 1, 1, 1) };
        var result = DairyDeposit.Calculate(Full, lines);
        Assert.IsTrue(result.Outcome == Status.Success);
        Assert.IsTrue(result.TotalGrosze == long.MaxValue);
        Assert.IsTrue(result.Units["A"] == long.MaxValue);
    }

    [Test]
    public void AllReturned()
    {
        var lines = new Line[] { new Line("A", 1, 2, 3, 125) };
        var result = DairyDeposit.Calculate(Full, lines);
        Assert.IsTrue(result.Outcome == Status.Success);
        Assert.IsTrue(result.TotalGrosze == 0);
        Assert.IsTrue(result.Units["A"] == 0);
    }
}
