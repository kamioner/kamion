using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.WindowRackReceipt;

namespace Game.Tests
{
    // WORKING_VALUE: sample window IDs and journal entries.
    public class B4611Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private const Decision A = Decision.Accepted;
        private const Decision R = Decision.Refused;
        private static readonly (string, Decision)[] Empty = Array.Empty<(string, Decision)>();

        [Test]
        public void CorrectionsReplaceBothWaysAndOnlyRefusalsReturn()
        {
            var ids = new[] { "z", "a", "Z", "B", "A", "b" };
            var log = new[] { ("a", R), ("B", A), ("a", A), ("B", R), ("B", R), ("A", A), ("b", R) };
            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, ids, log);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { "A", "a" }, result.Plan.Accepted);
            CollectionAssert.AreEqual(new[] { "B", "b" }, result.Plan.Refused);
            CollectionAssert.AreEqual(new[] { "Z", "z" }, result.Plan.Undecided);
            CollectionAssert.AreEqual(new[] { "B", "b" }, result.Plan.Returns);
            CollectionAssert.AreEqual(new[] { "z", "a", "Z", "B", "A", "b" }, ids);
            CollectionAssert.AreEqual(new[] { ("a", R), ("B", A), ("a", A), ("B", R), ("B", R), ("A", A), ("b", R) }, log);
        }

        [Test]
        public void EmptyJournalLeavesEverythingPending()
        {
            var plan = Evaluate(Pallets, new[] { "X" }, Empty).Plan;
            CollectionAssert.AreEqual(new[] { "X" }, plan.Undecided);
            Assert.AreEqual(0, plan.Returns.Count);
            Assert.AreEqual(0, plan.Accepted.Count);
        }

        [Test]
        public void EmptyManifestAndJournalYieldEmptyPlan()
        {
            var plan = Evaluate(Pallets, Array.Empty<string>(), Empty).Plan;
            Assert.AreEqual(0, plan.Accepted.Count);
            Assert.AreEqual(0, plan.Refused.Count);
            Assert.AreEqual(0, plan.Undecided.Count);
        }

        [Test]
        public void MissingOrUnknownDeclarationSkipsInputs()
        {
            var missing = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, missing.Status);
            Assert.IsNull(missing.Plan);
            var unknown = Evaluate((CargoFit.Feature)int.MaxValue, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
        }

        [Test]
        public void NoPalletsSkipsInputs()
        {
            var result = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void MissingInputsAreErrors()
        {
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, new[] { "A" }, null));
        }

        [Test]
        public void DuplicateDefinitionsAreErrors()
        {
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { "A", "A" }, Empty));
        }

        [Test]
        public void RejectsBlankIdsInBothInputs()
        {
            foreach (string id in new string[] { null, "", " " })
            {
                Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { id }, Empty));
                Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { "A" }, new[] { (id, R) }));
            }
        }

        [Test]
        public void ForeignIdInvalidatesWholeJournal()
        {
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { "A" }, new[] { ("A", A), ("a", R) }));
        }

        [Test]
        public void InvalidDecisionCannotBeMaskedByCorrection()
        {
            foreach (var value in new[] { int.MinValue, 0, int.MaxValue })
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    Evaluate(Pallets, new[] { "A" }, new[] { ("A", (Decision)value), ("A", R) }));
        }
    }
}
