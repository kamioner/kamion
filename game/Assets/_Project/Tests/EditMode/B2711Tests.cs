using Game.Gameplay;
using static Game.Gameplay.GrainSilo;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;
using NUnit.Framework;

// WORKING_VALUE: all grain IDs, silo IDs and masses are test fixtures.
public class B2711Tests
{
    static Silo Bin(string id, long capacity, long stored = 0, long reserved = 0,
        bool active = true, string grain = "wheat")
        => new Silo(id, active, new[] { "oats", grain }, capacity, stored, reserved);

    static void Check(Feature? declared, Verdict expectedFit, Outcome expected,
        long kg, Silo[] bins, string id = null, long? remaining = null)
    {
        var fit = CargoFit.Check(Feature.LooseBulk, declared);
        var result = GrainSilo.Select(declared, "wheat", kg, bins);
        Assert.AreEqual(expectedFit, fit.Status);
        Assert.AreEqual(expected, result.Status);
        Assert.AreEqual(id, result.SiloId);
        Assert.AreEqual(remaining, result.RemainingKg);
    }

    [Test]
    public void UnknownDeclaration() =>
        Check(null, Verdict.Unknown, Outcome.Unknown,
            0, null);

    [Test]
    public void EmptyDeclaration() =>
        Check(Feature.None, Verdict.Incompatible, Outcome.Incompatible,
            0, null);

    [Test]
    public void WholeDelivery() =>
        Check(Feature.LooseBulk, Verdict.Compatible, Outcome.NoSolution,
            100, new[] { Bin("A", 60), Bin("B", 50) });

    [Test]
    public void ReservationsAndFilters() =>
        Check(Feature.LooseBulk, Verdict.Compatible, Outcome.Selected,
            100, new[] {
                Bin("A", 110), Bin("B", 150, 20, 25), Bin("C", 100, active: false),
                Bin("D", 100, grain: "rye"), Bin("E", 101, 0, 2) }, "B", 5);

    [Test]
    public void OrdinalTie() =>
        Check(Feature.LooseBulk, Verdict.Compatible, Outcome.Selected,
            100, new[] { Bin("a", 100), Bin("Z", 100) }, "Z", 0);

    [Test]
    public void InvalidMass() =>
        Check(Feature.LooseBulk, Verdict.Compatible, Outcome.InvalidInput,
            0, new[] { Bin("A", 100) });

    [Test]
    public void OverflowGuard() =>
        Check(Feature.LooseBulk, Verdict.Compatible, Outcome.InvalidInput,
            1, new[] { Bin("A", 1), Bin("B", long.MaxValue, long.MaxValue, 1) });

    [Test]
    public void MaximumDelivery() =>
        Check(Feature.LooseBulk, Verdict.Compatible, Outcome.Selected,
            long.MaxValue, new[] { Bin("A", long.MaxValue) }, "A", 0);

    [Test]
    public void DuplicateId() =>
        Check(Feature.LooseBulk, Verdict.Compatible, Outcome.InvalidInput,
            1, new[] { Bin("A", 2), Bin("A", 3) });
}
