using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ExhibitSeal;

public class B2909Tests
{
    // All fixtures are WORKING_VALUE.
    private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
    private static readonly (string, string)[] Empty = Array.Empty<(string, string)>();
    private static readonly (string, string)[] Pair = { ("A", "1"), ("B", "2") };

    [Test]
    public void GatePrecedesValidation()
    {
        var unknown = Compare(null, null, null);
        Assert.AreEqual(Outcome.Unknown, unknown.Status);
        Assert.IsNull(unknown.ByCrate);
        var blocked = Compare(CargoFit.Feature.None, null, null);
        Assert.AreEqual(Outcome.Incompatible, blocked.Status);
        Assert.IsNull(blocked.ByCrate);
    }

    [Test]
    public void SwappedSealsFailOnBothCrates()
    {
        var result = Compare(Pallets, Pair, new[] { ("B", "1"), ("A", "2") });
        Assert.AreEqual(Outcome.Compared, result.Status);
        Assert.AreEqual(2, result.ByCrate.Count);
        Assert.AreEqual(Finding.OtherCrateSeal, result.ByCrate["A"]);
        Assert.AreEqual(Finding.OtherCrateSeal, result.ByCrate["B"]);
    }

    [Test]
    public void ClassifiesEveryCrateOnce()
    {
        var result = Compare(Pallets,
            new[] { ("D", "4"), ("B", "2"), ("A", "1"), ("C", "3") },
            new[] { ("a", "2"), ("C", "1"), ("D", "x"), ("A", "1") });
        Assert.AreEqual(Outcome.Compared, result.Status);
        Assert.AreEqual("A,B,C,D,a", string.Join(",", result.ByCrate.Keys));
        Assert.AreEqual(Finding.Match, result.ByCrate["A"]);
        Assert.AreEqual(Finding.MissingReading, result.ByCrate["B"]);
        Assert.AreEqual(Finding.OtherCrateSeal, result.ByCrate["C"]);
        Assert.AreEqual(Finding.UnknownSeal, result.ByCrate["D"]);
        Assert.AreEqual(Finding.ExtraCrate, result.ByCrate["a"]);
    }

    [Test]
    public void RejectsAmbiguousOrEmptyIds()
    {
        Assert.AreEqual(Outcome.InvalidInput, Compare(Pallets, null, Empty).Status);
        Assert.AreEqual(Outcome.InvalidInput, Compare(Pallets, Pair, null).Status);
        Assert.AreEqual(Outcome.InvalidInput, Compare(Pallets, new[] { ("A", "1"), ("B", "1") }, Empty).Status);
        var duplicate = new[] { ("A", "1"), ("A", "2") };
        Assert.AreEqual(Outcome.InvalidInput, Compare(Pallets, duplicate, Empty).Status);
        var invalid = Compare(Pallets, Pair, duplicate);
        Assert.AreEqual(Outcome.InvalidInput, invalid.Status);
        Assert.IsNull(invalid.ByCrate);
        Assert.AreEqual(Outcome.InvalidInput, Compare(Pallets, new[] { (" ", "1") }, Empty).Status);
        Assert.AreEqual(Outcome.InvalidInput, Compare(Pallets, Pair, new[] { ("A", "") }).Status);
    }

    [Test]
    public void EmptyInputsAndPerfectMatch()
    {
        Assert.AreEqual(Outcome.NoSolution, Compare(Pallets, Empty, Empty).Status);
        Assert.AreEqual(Finding.ExtraCrate, Compare(Pallets, Empty, Pair).ByCrate["A"]);
        Assert.AreEqual(Finding.MissingReading, Compare(Pallets, Pair, Empty).ByCrate["B"]);
        var result = Compare(Pallets, Pair, Pair);
        Assert.AreEqual(Outcome.Compared, result.Status);
        Assert.AreEqual(2, result.ByCrate.Count);
        Assert.AreEqual(Finding.Match, result.ByCrate["A"]);
        Assert.AreEqual(Finding.Match, result.ByCrate["B"]);
    }
}
