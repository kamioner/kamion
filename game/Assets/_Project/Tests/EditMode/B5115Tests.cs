using System;
using NUnit.Framework;
using Game.Gameplay;
using Stand = Game.Gameplay.FencingReturns.Stand;

namespace Game.Tests.EditMode
{
    public class B5115Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        // WORKING_VALUE
        private static Stand[] Issued => new[] { new Stand("A", 300), new Stand("B", 500) };

        [Test]
        public void RefundsAOnceAndSeparatesDiscrepancies()
        {
            var outcome = FencingReturns.Reconcile(Pallets, Issued, new[] { "A", "A", "X" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Status);
            Assert.AreEqual(300L, outcome.Result.RefundGr);
            CollectionAssert.AreEqual(new[] { "B" }, outcome.Result.Missing);
            CollectionAssert.AreEqual(new[] { "X" }, outcome.Result.Foreign);
            CollectionAssert.AreEqual(new[] { "A" }, outcome.Result.Duplicates);
        }

        [Test]
        public void UsesFirstForeignAndSecondOccurrenceOrderWithoutMutatingInputs()
        {
            var issued = Issued;
            var scans = new[] { "B", "Z", "a", "Z", "B", "Z", "A" };
            var result = FencingReturns.Reconcile(Pallets, issued, scans).Result;
            Assert.AreEqual(800L, result.RefundGr);
            CollectionAssert.IsEmpty(result.Missing);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, result.Foreign);
            CollectionAssert.AreEqual(new[] { "Z", "B" }, result.Duplicates);
            CollectionAssert.AreEqual(Issued, issued);
            CollectionAssert.AreEqual(new[] { "B", "Z", "a", "Z", "B", "Z", "A" }, scans);
        }

        [Test]
        public void NoScansLeavesAllMissingInOrdinalOrder()
        {
            var result = FencingReturns.Reconcile(Pallets,
                new[] { new Stand("a", 0), new Stand("B", 500) }, Array.Empty<string>()).Result;
            Assert.AreEqual(0L, result.RefundGr);
            CollectionAssert.AreEqual(new[] { "B", "a" }, result.Missing);
        }

        [Test]
        public void RejectsDuplicateDefinitions()
        {
            Assert.Throws<ArgumentException>(() => FencingReturns.Reconcile(Pallets,
                new[] { new Stand("A", 0), new Stand("A", 1) }, Array.Empty<string>()));
        }

        [TestCase(" ", 0)]
        [TestCase(null, 1)]
        [TestCase("A", -1)]
        public void RejectsInvalidStand(string id, int deposit)
        {
            Assert.Throws<ArgumentException>(() => FencingReturns.Reconcile(Pallets,
                new[] { new Stand(id, deposit) }, Array.Empty<string>()));
        }

        [Test]
        public void RejectsBlankScan()
        {
            Assert.Throws<ArgumentException>(() =>
                FencingReturns.Reconcile(Pallets, Issued, new[] { "A", " " }));
        }

        [Test]
        public void RejectsNullCollections()
        {
            Assert.Throws<ArgumentNullException>(() => FencingReturns.Reconcile(Pallets, null, Array.Empty<string>()));
            Assert.Throws<ArgumentNullException>(() => FencingReturns.Reconcile(Pallets, Issued, null));
        }

        [Test]
        public void ChecksOnlyRefundedAmountsForOverflow()
        {
            var issued = new[] { new Stand("A", long.MaxValue), new Stand("B", 1) };
            Assert.AreEqual(long.MaxValue,
                FencingReturns.Reconcile(Pallets, issued, new[] { "A", "A" }).Result.RefundGr);
            Assert.Throws<OverflowException>(() =>
                FencingReturns.Reconcile(Pallets, issued, new[] { "A", "B" }));
        }

        [Test]
        public void UnknownDeclarationStopsBeforeReconciliation()
        {
            var outcome = FencingReturns.Reconcile(null, Issued, new[] { "A" });
            Assert.AreEqual(CargoFit.Verdict.Unknown, outcome.Status);
            Assert.IsNull(outcome.Result);
        }

        [Test]
        public void MissingPalletCapabilityStopsBeforeReconciliation()
        {
            var outcome = FencingReturns.Reconcile(CargoFit.Feature.None, Issued, new[] { "A" });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, outcome.Status);
            Assert.IsNull(outcome.Result);
        }
    }
}
