using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BookRelayFreightBill;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: sample IDs and contract amounts in PLN grosze.
    public sealed class B7414Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void RefusalDoesNotConsumeLimit()
        {
            var events = new[] { new Receipt("Z", true), new Receipt("X", false), new Receipt("A", true) };
            var outcome = Calculate(Pallets | Feature.Refrigeration, 500, 35, 2, events);
            Assert.AreEqual(Verdict.Compatible, outcome.Status);
            var bill = outcome.Result.Value;
            Assert.AreEqual(570L, bill.TotalGrosze);
            Assert.AreEqual(2, bill.AcceptedCount);
            CollectionAssert.AreEqual(new[] { "Z", "A" }, bill.BilledCrateIds);
        }

        [Test]
        public void CapPreservesOrderAndRepeatedCallsLeaveInputIntact()
        {
            var events = new[] { new Receipt("z", true), new Receipt("Z", true), new Receipt("A", true) };
            var original = (Receipt[])events.Clone();
            var first = Calculate(Pallets, 500, 35, 2, events).Result.Value;
            var again = Calculate(Pallets, 500, 35, 2, events).Result.Value;
            Assert.AreEqual(3, first.AcceptedCount);
            Assert.AreEqual(570L, first.TotalGrosze);
            CollectionAssert.AreEqual(new[] { "z", "Z" }, first.BilledCrateIds);
            CollectionAssert.AreEqual(original, events);
            Assert.AreEqual(first.TotalGrosze, again.TotalGrosze);
            CollectionAssert.AreEqual(first.BilledCrateIds, again.BilledCrateIds);
        }

        [Test]
        public void BaseRemainsDue()
        {
            Assert.AreEqual(500L, Calculate(Pallets, 500, 35, 2, Array.Empty<Receipt>()).Result.Value.TotalGrosze);
            var refused = Calculate(Pallets, 500, 35, 2, new[] { new Receipt("R", false) }).Result.Value;
            Assert.AreEqual(0, refused.AcceptedCount);
            Assert.AreEqual(500L, refused.TotalGrosze);
            Assert.AreEqual(500L, Calculate(Pallets, 500, 35, 0, new[] { new Receipt("A", true) }).Result.Value.TotalGrosze);
        }

        [Test]
        public void MissingUnknownOrUnsuitableDeclarationHasNoBill()
        {
            var empty = Array.Empty<Receipt>();
            var missing = Calculate(null, 500, 35, 2, empty);
            var unknown = Calculate((Feature)8 | Pallets, 500, 35, 2, empty);
            var unsuitable = Calculate(Feature.None, 500, 35, 2, empty);
            Assert.AreEqual(Verdict.Unknown, missing.Status);
            Assert.IsFalse(missing.Result.HasValue);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsFalse(unknown.Result.HasValue);
            Assert.AreEqual(Verdict.Incompatible, unsuitable.Status);
            Assert.IsFalse(unsuitable.Result.HasValue);
        }

        [Test]
        public void InvalidContractOrReceiptsThrow()
        {
            var empty = Array.Empty<Receipt>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, -1, 0, 0, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, -1, 0, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, 0, -1, empty));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, 0, 0, 0, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, 0, 0, new Receipt[1]));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, 0, 0, new[] { new Receipt(" ", false) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, 0, 0, new[] { new Receipt(" A", true) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, 0, 1, new[] { new Receipt("A", true), new Receipt("A", false) }));
        }

        [Test]
        public void OverflowCheckedAfterCapping()
        {
            var pair = new[] { new Receipt("A", true), new Receipt("B", true) };
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, 0, long.MaxValue, 1, pair).Result.Value.TotalGrosze);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, long.MaxValue, 2, pair));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, long.MaxValue, 1, 1, pair));
        }
    }
}
