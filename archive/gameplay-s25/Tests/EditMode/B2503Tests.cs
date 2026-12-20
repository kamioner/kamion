using Game.Gameplay;
using static Game.Gameplay.QuarryResidue;
using static Game.Gameplay.QuarryResidue.Bed;
using static Game.Gameplay.QuarryResidue.Decision;
using static Game.Gameplay.CargoFit.Feature;
using NUnit.Framework;

public sealed class B2503Tests
{
    // WORKING_VALUE: all sample IDs, declarations and transition rules.
    private static readonly Rule[] empty = System.Array.Empty<Rule>();
    private static readonly Rule[] forward = { new Rule("A", "B", true) };
    private static readonly Rule[] both = { forward[0], new Rule("B", "A", false) };
    private static readonly Rule[] duplicate = { forward[0], new Rule("A", "B", false) };
    private static readonly Rule[] malformed = { forward[0], new Rule(" ", "C", true) };

    private static void Verify(CargoFit.Feature? declared, Bed bed, string previous,
        string next, Rule[] rules, Decision expected)
    {
        var actual = QuarryResidue.Check(declared, bed, previous, next, rules);
        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public void RequiresCompatibleCargoFit()
    {
        Verify(null, Residue, "A", "B", forward, Unknown);
        Verify(None, Residue, "A", "B", forward, Incompatible);
    }

    [Test]
    public void ChecksExactOrderedPairOnlyForResidue()
    {
        Verify(LooseBulk, Clean, null, "B", empty, Ready);
        Verify(LooseBulk, Residue, "A", "B", forward, Ready);
        Verify(LooseBulk, Residue, "B", "A", forward, NoDecision);
        Verify(LooseBulk, Residue, "B", "A", both, CleaningRequired);
        Verify(LooseBulk, Residue, "a", "B", forward, NoDecision);
        Verify(LooseBulk, Residue, "A", "A", empty, NoDecision);
    }

    [Test]
    public void RejectsInvalidStateAndRules()
    {
        Verify(LooseBulk, Clean, "A", "B", empty, InvalidInput);
        Verify(LooseBulk, Residue, null, "B", empty, InvalidInput);
        Verify(LooseBulk, Residue, "A", " ", forward, InvalidInput);
        Verify(LooseBulk, Residue, "A", "B", null, InvalidInput);
        Verify(LooseBulk, Residue, "A", "B", duplicate, InvalidInput);
        Verify(LooseBulk, Residue, "A", "B", malformed, InvalidInput);
    }
}
