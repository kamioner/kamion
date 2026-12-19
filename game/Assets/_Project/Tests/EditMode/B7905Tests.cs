using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PaneRescueBalance;
using Op = Game.Gameplay.PaneRescueBalance.Action;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses, arms and limits in g, mm and g*mm.
    public class B7905Tests
    {
        static readonly (string, long, long)[] Crates = { ("A", 2, 6), ("a", 3, 4), ("B", 1, 1) };

        [Test]
        public void EqualMomentsAtInclusiveLimitAreRepeatable()
        {
            var crates = ((string, long, long)[])Crates.Clone();
            var ops = new[] { ("A", Side.Left, Op.Add), ("a", Side.Right, Op.Add),
                ("A", Side.Left, Op.Remove), ("a", Side.Right, Op.Remove), ("A", Side.Right, Op.Add) };
            var original = ops.Clone();
            var r = Evaluate(Feature.Pallets | Feature.LooseBulk, 12, crates, ops);
            Assert.That(r.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(r.Status, Is.EqualTo(Outcome.WithinLimit));
            Assert.That(r.FirstExceeded, Is.Null);
            Assert.That(r.Steps.Count, Is.EqualTo(5));
            Assert.That(r.Steps[0].DifferenceGmm, Is.EqualTo(12));
            Assert.That(r.Steps[1].Heavier, Is.Null);
            Assert.That(r.Steps[2].DifferenceGmm, Is.EqualTo(-12));
            Assert.That(r.Steps[3].DifferenceGmm, Is.Zero);
            Assert.That(r.Steps[4].Heavier, Is.EqualTo(Side.Right));
            Assert.That(Evaluate(Feature.Pallets, 12, crates, ops).Steps, Is.EqualTo(r.Steps));
            Assert.That(crates, Is.EqualTo(Crates));
            Assert.That(ops, Is.EqualTo(original));
        }

        [TestCase(Side.Left, 13)]
        [TestCase(Side.Right, -13)]
        public void FirstTransientExcessSurvivesRecovery(Side side, int difference)
        {
            var ops = new[] { ("A", side, Op.Add), ("B", side, Op.Add), ("B", side, Op.Remove),
                ("B", side, Op.Add), ("A", side, Op.Remove) };
            var r = Evaluate(Feature.Pallets, 12, Crates, ops);
            Assert.That(r.Status, Is.EqualTo(Outcome.Exceeded));
            Assert.That(r.FirstExceeded.Value.Number, Is.EqualTo(2));
            Assert.That(r.FirstExceeded.Value.Heavier, Is.EqualTo(side));
            Assert.That(r.FirstExceeded.Value.DifferenceGmm, Is.EqualTo(difference));
            Assert.That(r.Steps[4].DifferenceGmm, Is.EqualTo(difference / 13));
        }

        [Test]
        public void RemovingCounterweightCanCauseFirstExcess()
        {
            var r = Evaluate(Feature.Pallets, 12, Crates, new[] { ("A", Side.Right, Op.Add),
                ("a", Side.Left, Op.Add), ("B", Side.Left, Op.Add), ("A", Side.Right, Op.Remove) });
            Assert.That(r.FirstExceeded.Value.Number, Is.EqualTo(4));
            Assert.That(r.FirstExceeded.Value.DifferenceGmm, Is.EqualTo(13));
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.Refrigeration, Verdict.Incompatible)]
        public void FitBeforeValidation(Feature? declared, Verdict expected)
        {
            var r = Evaluate(declared, -1, null, null);
            Assert.That(r.Fit, Is.EqualTo(expected));
            Assert.That(r.Status, Is.Null);
            Assert.That(r.Steps, Is.Null);
            Assert.That(r.FirstExceeded, Is.Null);
        }

        [TestCase(null, 1, 1)]
        [TestCase(" ", 1, 1)]
        [TestCase("A", 0, 1)]
        [TestCase("A", 1, -1)]
        [TestCase("A", long.MaxValue, 2)]
        public void BadDefinition(string id, long mass, long arm)
        {
            Assert.That(Evaluate(Feature.Pallets, 0, new[] { (id, mass, arm) },
                new[] { (id, Side.Left, Op.Add) }).Status, Is.EqualTo(Outcome.InvalidData));
        }

        [TestCase("foreign", Side.Left, Op.Remove)]
        [TestCase("a", Side.Right, Op.Remove)]
        [TestCase("A", Side.Right, Op.Remove)]
        [TestCase("A", Side.Right, Op.Add)]
        [TestCase("B", (Side)9, Op.Add)]
        [TestCase("A", Side.Left, (Op)9)]
        [TestCase(null, Side.Left, Op.Add)]
        public void InvalidAfterExcessDiscardsTrace(string id, Side side, Op action)
        {
            var r = Evaluate(Feature.Pallets, 0, Crates, new[] { ("A", Side.Left, Op.Add), (id, side, action) });
            Assert.That(r.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(r.Steps, Is.Null);
            Assert.That(r.FirstExceeded, Is.Null);
        }

        [Test]
        public void RejectsDuplicateDefinitionsMissingListsAndNegativeLimit()
        {
            var ops = new[] { ("A", Side.Left, Op.Add) };
            Assert.That(Evaluate(Feature.Pallets, 0, new[] { Crates[0], Crates[0] }, ops).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Feature.Pallets, 0, null, ops).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Feature.Pallets, 0, Crates, null).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Feature.Pallets, -1, Crates, ops).Status, Is.EqualTo(Outcome.InvalidData));
        }

        [Test]
        public void ExactMaximumAndOverflowOfSideTotal()
        {
            var crates = new[] { ("A", long.MaxValue, 1L), ("B", 1L, 1L) };
            var add = ("A", Side.Right, Op.Add);
            Assert.That(Evaluate(Feature.Pallets, long.MaxValue, crates, new[] { add }).Status,
                Is.EqualTo(Outcome.WithinLimit));
            Assert.That(Evaluate(Feature.Pallets, long.MaxValue, crates,
                new[] { add, ("B", Side.Right, Op.Add) }).Status, Is.EqualTo(Outcome.InvalidData));
        }
    }
}
