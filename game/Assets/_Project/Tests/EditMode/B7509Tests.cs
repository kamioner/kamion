using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ClockDialOrder;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate IDs and precedence rules.
    public class B7509Tests
    {
        private static readonly (string, string)[] NoRules = Array.Empty<(string, string)>();

        [Test]
        public void BranchAndJoinReconsiderNewlyAvailableIds()
        {
            var ids = new[] { "Z", "C", "B", "A", "D" };
            var rules = new[] { ("D", "C"), ("D", "B"), ("B", "A"), ("C", "A"), ("D", "B") };
            var first = Plan(Feature.Pallets | Feature.Refrigeration, ids, rules);
            Assert.AreEqual(Verdict.Compatible, first.Fit);
            Assert.AreEqual(Outcome.Planned, first.Status);
            CollectionAssert.AreEqual(new[] { "D", "B", "C", "A", "Z" }, first.Order);
            CollectionAssert.AreEqual(first.Order, Plan(Feature.Pallets, ids, rules).Order);
            CollectionAssert.AreEqual(new[] { "Z", "C", "B", "A", "D" }, ids);
            CollectionAssert.AreEqual(new[] { ("D", "C"), ("D", "B"), ("B", "A"), ("C", "A"), ("D", "B") }, rules);
        }

        [Test]
        public void IndependentIdsUseOrdinalOrder()
        {
            var result = Plan(Feature.Pallets, new[] { "a", "Z", "2", "10" }, NoRules);
            CollectionAssert.AreEqual(new[] { "10", "2", "Z", "a" }, result.Order);
        }

        [Test]
        public void EmptyManifestNeedsNoMoves()
        {
            var result = Plan(Feature.Pallets, Array.Empty<string>(), NoRules);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.IsEmpty(result.Order);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CycleDiscardsIndependentPrefix(bool self)
        {
            var result = Plan(Feature.Pallets, new[] { "A", "B", "C" },
                self ? new[] { ("B", "B") } : new[] { ("B", "C"), ("C", "B") });
            Assert.AreEqual(Outcome.Cycle, result.Status);
            Assert.IsEmpty(result.Order);
        }

        [TestCase("X", "A")]
        [TestCase("A", "X")]
        [TestCase(null, "A")]
        [TestCase("A", null)]
        public void UnknownEndpointIsInvalid(string before, string after)
        {
            var result = Plan(Feature.Pallets, new[] { "A" }, new[] { (before, after) });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsEmpty(result.Order);
        }

        [TestCase("A")]
        [TestCase(" ")]
        [TestCase("")]
        [TestCase(null)]
        public void RejectsDuplicateOrMissingId(string id)
        {
            var result = Plan(Feature.Pallets, new[] { "A", id }, NoRules);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsEmpty(result.Order);
        }

        [Test]
        public void MissingCollectionsAreInvalid()
        {
            Assert.AreEqual(Outcome.InvalidData, Plan(Feature.Pallets, null, NoRules).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Feature.Pallets, new[] { "A" }, null).Status);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void FitPrecedesValidation(Feature? declared, Verdict expected)
        {
            var result = Plan(declared, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Status);
            Assert.IsEmpty(result.Order);
        }
    }
}
