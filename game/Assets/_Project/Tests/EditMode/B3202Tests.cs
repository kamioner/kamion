using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StageTourVariant;

public class B3202Tests
{
    // WORKING_VALUE: all sample ratings, capacities and loads.
    private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

    [Test]
    public void SelectsByRatingThenMassThenOrdinalId()
    {
        var sets = new[]
        {
            new Variant("top", true, 10, 450, 5),
            new Variant("heavy", true, 9, 500, 4),
            new Variant("a", true, 9, 400, 3),
            new Variant("Z", true, 9, 400, 4),
            new Variant("light", true, 8, 100, 1),
            new Variant("partial", false, 11, 100, 1)
        };
        var original = (Variant[])sets.Clone();
        var result = Choose(Pallets, 500, 4, sets);
        Assert.AreEqual(Outcome.Selected, result.Status);
        Assert.AreEqual(original[3], result.Selected.Value);
        Assert.AreEqual(2, result.Rejected.Count);
        Assert.AreEqual(Reason.TooManyPallets, result.Rejected["top"]);
        Assert.AreEqual(Reason.Incomplete, result.Rejected["partial"]);
        for (int i = 0; i < sets.Length; i++)
            Assert.AreEqual(original[i], sets[i]);
        System.Array.Reverse(sets);
        Assert.AreEqual("Z", Choose(Pallets, 500, 4, sets).Selected.Value.Id);
    }

    [Test]
    public void StopsBeforeValidation()
    {
        Assert.AreEqual(Outcome.Unknown, Choose(null, -1, -1, null).Status);
        Assert.AreEqual(Outcome.Incompatible, Choose(CargoFit.Feature.None, -1, -1, null).Status);
        Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, -1, -1, null).Status);
    }

    [Test]
    public void ReportsAllViolationsWithoutSelection()
    {
        var result = Choose(Pallets, 500, 4, new[]
        {
            new Variant("x", false, 1, 501, 5),
            new Variant("y", true, 2, 501, 4)
        });
        Assert.AreEqual(Outcome.Infeasible, result.Status);
        Assert.AreEqual(false, result.Selected.HasValue);
        Assert.AreEqual(Reason.Incomplete | Reason.Overweight | Reason.TooManyPallets, result.Rejected["x"]);
        Assert.AreEqual(Reason.Overweight, result.Rejected["y"]);
        Assert.AreEqual(Outcome.Infeasible, Choose(Pallets, 500, 4, System.Array.Empty<Variant>()).Status);
    }

    [Test]
    public void RejectsInvalidInputAsAWhole()
    {
        var valid = new Variant("ok", true, 1, 1, 1);
        foreach (var bad in new[]
        {
            default(Variant), valid, new Variant(" ", true, 1, 1, 1),
            new Variant("x", true, -1, 1, 1), new Variant("x", true, 1, -1, 1),
            new Variant("x", true, 1, 1, -1)
        })
        {
            var result = Choose(Pallets, 1, 1, new[] { valid, bad });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(false, result.Selected.HasValue);
            Assert.AreEqual(0, result.Rejected.Count);
        }
        Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, -1, 1, new[] { valid }).Status);
        Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 1, -1, new[] { valid }).Status);
        Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 1, 1, null).Status);
    }

    [Test]
    public void AcceptsExactLimitsWithoutOverflow()
    {
        const int max = int.MaxValue;
        var set = new Variant("max", true, max, max, max);
        Assert.AreEqual(set, Choose(Pallets, max, max, new[] { set }).Selected.Value);
    }
}
