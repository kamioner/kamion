using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PotteryRunTransfer;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — fikcyjne identyfikatory tac przy przekazaniu w wypalarni.
    public sealed class B9508Tests
    {
        private static readonly CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalMixedHandoverReportsMissingUnexpectedDuplicatesAndUniqueMatches()
        {
            var manifest = new[] { "T-10", "T-20", "T-30", "T-40" };
            var scans = new[] { "T-30", "T-10", "T-30", "T-99", "T-99", "T-99", "T-02", "T-10" };

            var result = Evaluate(Pallets, manifest, scans);

            Assert.AreEqual(Outcome.Discrepancy, result.Status);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.IsNotNull(result.Report);
            Assert.IsFalse(result.Report.IsExactMatch);
            Assert.AreEqual(2, result.Report.MatchedCount);
            CollectionAssert.AreEqual(new[] { "T-20", "T-40" }, result.Report.Missing);
            CollectionAssert.AreEqual(new[] { "T-02", "T-99" }, result.Report.Unexpected);
            CollectionAssert.AreEqual(new[] { "T-10", "T-30", "T-99" }, result.Report.Duplicates);
            Assert.AreEqual(manifest.Length, result.Report.MatchedCount + result.Report.Missing.Count);
        }

        [Test]
        public void ExactMatchIgnoresScanOrderAndAllowsExtraCargoFeatures()
        {
            var manifest = new[] { "T-01", "T-02", "t-02" };
            var scans = new[] { "t-02", "T-01", "T-02" };

            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, manifest, scans);

            Assert.AreEqual(Outcome.Matched, result.Status);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.IsNotNull(result.Report);
            Assert.IsTrue(result.Report.IsExactMatch);
            Assert.AreEqual(3, result.Report.MatchedCount);
            CollectionAssert.IsEmpty(result.Report.Missing);
            CollectionAssert.IsEmpty(result.Report.Unexpected);
            CollectionAssert.IsEmpty(result.Report.Duplicates);
        }

        [Test]
        public void EmptyScansReportsAllManifestTraysMissingInOrdinalOrder()
        {
            var manifest = new[] { "b", "A", "a" };
            var scans = new string[0];

            var result = Evaluate(Pallets, manifest, scans);

            Assert.AreEqual(Outcome.Discrepancy, result.Status);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.IsNotNull(result.Report);
            Assert.AreEqual(0, result.Report.MatchedCount);
            CollectionAssert.AreEqual(new[] { "A", "a", "b" }, result.Report.Missing);
            CollectionAssert.IsEmpty(result.Report.Unexpected);
            CollectionAssert.IsEmpty(result.Report.Duplicates);
        }

        [Test]
        public void DuplicateValidScanPreventsExactMatchWithoutDoubleCounting()
        {
            var manifest = new[] { "T-1", "T-2" };
            var scans = new[] { "T-1", "T-2", "T-1", "T-1" };

            var result = Evaluate(Pallets, manifest, scans);

            Assert.AreEqual(Outcome.Discrepancy, result.Status);
            Assert.IsNotNull(result.Report);
            Assert.IsFalse(result.Report.IsExactMatch);
            Assert.AreEqual(2, result.Report.MatchedCount);
            CollectionAssert.IsEmpty(result.Report.Missing);
            CollectionAssert.IsEmpty(result.Report.Unexpected);
            CollectionAssert.AreEqual(new[] { "T-1" }, result.Report.Duplicates);
        }

        [Test]
        public void RepeatedForeignScanAppearsOnceInBothWarningLists()
        {
            var manifest = new[] { "T-1" };
            var scans = new[] { "T-1", "X-9", "X-9", "X-9" };

            var result = Evaluate(Pallets, manifest, scans);

            Assert.AreEqual(Outcome.Discrepancy, result.Status);
            Assert.IsNotNull(result.Report);
            Assert.AreEqual(1, result.Report.MatchedCount);
            CollectionAssert.IsEmpty(result.Report.Missing);
            CollectionAssert.AreEqual(new[] { "X-9" }, result.Report.Unexpected);
            CollectionAssert.AreEqual(new[] { "X-9" }, result.Report.Duplicates);
        }

        [Test]
        public void SingleTrayBoundaryExactAndMismatch()
        {
            var matched = Evaluate(Pallets, new[] { "T-1" }, new[] { "T-1" });
            Assert.AreEqual(Outcome.Matched, matched.Status);
            Assert.AreEqual(1, matched.Report.MatchedCount);

            var mismatched = Evaluate(Pallets, new[] { "T-1" }, new[] { "T-2" });
            Assert.AreEqual(Outcome.Discrepancy, mismatched.Status);
            Assert.AreEqual(0, mismatched.Report.MatchedCount);
            CollectionAssert.AreEqual(new[] { "T-1" }, mismatched.Report.Missing);
            CollectionAssert.AreEqual(new[] { "T-2" }, mismatched.Report.Unexpected);
            CollectionAssert.IsEmpty(mismatched.Report.Duplicates);
        }

        [Test]
        public void CargoFitGateRunsBeforeInputValidation()
        {
            var unknownNull = Evaluate(null, null, null);
            Assert.AreEqual(Outcome.Unknown, unknownNull.Status);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.IsNull(unknownNull.Report);

            var unknownFlag = Evaluate((CargoFit.Feature)16, null, null);
            Assert.AreEqual(Outcome.Unknown, unknownFlag.Status);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.IsNull(unknownFlag.Report);

            foreach (var bad in new[]
            {
                CargoFit.Feature.None,
                CargoFit.Feature.Refrigeration,
                CargoFit.Feature.LooseBulk,
                CargoFit.Feature.Refrigeration | CargoFit.Feature.LooseBulk
            })
            {
                var incompatible = Evaluate(bad, null, null);
                Assert.AreEqual(Outcome.Incompatible, incompatible.Status);
                Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
                Assert.IsNull(incompatible.Report);
            }
        }

        [Test]
        public void InvalidInputsReturnNoPartialReport()
        {
            var validManifest = new[] { "T-1", "T-2" };
            var validScans = new[] { "T-1" };

            AssertInvalid(Evaluate(Pallets, null, validScans));
            AssertInvalid(Evaluate(Pallets, new string[0], validScans));
            AssertInvalid(Evaluate(Pallets, validManifest, null));
            AssertInvalid(Evaluate(Pallets, new[] { "T-1", "T-1" }, validScans));
            AssertInvalid(Evaluate(Pallets, new[] { "T-1", null }, validScans));
            AssertInvalid(Evaluate(Pallets, new[] { "T-1", "" }, validScans));
            AssertInvalid(Evaluate(Pallets, new[] { "T-1", "   " }, validScans));
            AssertInvalid(Evaluate(Pallets, validManifest, new[] { "T-1", "X-1", "X-1", null }));
            AssertInvalid(Evaluate(Pallets, validManifest, new[] { "T-1", "" }));
            AssertInvalid(Evaluate(Pallets, validManifest, new[] { "T-1", " \t " }));
        }

        [Test]
        public void DeterministicOrdinalOutputWithoutMutatingInputs()
        {
            var manifest = new[] { "t-2", "T-2", "T-1", "a" };
            var scans = new[] { "Z", "z", "T-2", "Z", "z", "T-2" };
            var manifestCopy = (string[])manifest.Clone();
            var scansCopy = (string[])scans.Clone();

            var first = Evaluate(Pallets, manifest, scans);
            var second = Evaluate(Pallets, manifest, scans);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Report.MatchedCount, second.Report.MatchedCount);
            CollectionAssert.AreEqual(new[] { "T-1", "a", "t-2" }, first.Report.Missing);
            CollectionAssert.AreEqual(first.Report.Missing, second.Report.Missing);
            CollectionAssert.AreEqual(new[] { "Z", "z" }, first.Report.Unexpected);
            CollectionAssert.AreEqual(first.Report.Unexpected, second.Report.Unexpected);
            CollectionAssert.AreEqual(new[] { "T-2", "Z", "z" }, first.Report.Duplicates);
            CollectionAssert.AreEqual(first.Report.Duplicates, second.Report.Duplicates);
            CollectionAssert.AreEqual(manifestCopy, manifest);
            CollectionAssert.AreEqual(scansCopy, scans);
        }

        private static void AssertInvalid(Result result)
        {
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.IsNull(result.Report);
        }
    }
}
