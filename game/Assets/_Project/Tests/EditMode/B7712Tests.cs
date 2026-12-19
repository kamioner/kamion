using System;
using Game.Gameplay;
using NUnit.Framework;
using Share = Game.Gameplay.CulletRecall.Share;

namespace Game.Tests
{
    // WORKING_VALUE: identyfikatory i masy przykładów w gramach.
    public sealed class B7712Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void TwoHitsHoldWholeTripOnce()
        {
            var rows = new[] { new Share("K", "A", 10), new Share("K", "B", 20),
                new Share("K", "C", 40), new Share("X", "C", 80) };
            var result = CulletRecall.Evaluate(Bulk, rows, new[] { "B", "A" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { "K" }, result.Report.HeldTripIds);
            Assert.AreEqual(30L, result.Report.ContaminatedGrams);
            Assert.AreEqual(70L, result.Report.HeldGrams);
        }

        [Test]
        public void InterleavedTripsKeepOrderAndInputs()
        {
            var rows = new[] { new Share("z", "a", 9), new Share("A", "A", 3),
                new Share("z", "A", 4), new Share("Z", "a", 8) };
            var ids = new[] { "B", "A" };
            var before = (Share[])rows.Clone();
            for (int pass = 0; pass < 2; pass++)
            {
                var report = CulletRecall.Evaluate(Bulk | CargoFit.Feature.Pallets, rows, ids).Report;
                CollectionAssert.AreEqual(new[] { "z", "A" }, report.HeldTripIds);
                Assert.AreEqual(7L, report.ContaminatedGrams);
                Assert.AreEqual(16L, report.HeldGrams);
                CollectionAssert.AreEqual(before, rows);
                CollectionAssert.AreEqual(new[] { "B", "A" }, ids);
            }
        }

        [Test]
        public void NoHitsGiveEmptyReport()
        {
            var rows = new[] { new Share("K", "a", 1) };
            var report = CulletRecall.Evaluate(Bulk, rows, new[] { "A" }).Report;
            Assert.AreEqual(0, report.HeldTripIds.Count);
            Assert.AreEqual(0L, report.ContaminatedGrams);
            Assert.AreEqual(0L, report.HeldGrams);
            Assert.AreEqual(0, CulletRecall.Evaluate(Bulk, Array.Empty<Share>(), Array.Empty<string>()).Report.HeldTripIds.Count);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = CulletRecall.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Report);
            var unsupported = CulletRecall.Evaluate((CargoFit.Feature)8 | Bulk, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Report);
            var incompatible = CulletRecall.Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Report);
        }

        [Test]
        public void RejectsDuplicatePairsAndRecalls()
        {
            var rows = new[] { new Share("K", "A", 1), new Share("X", "A", 1), new Share("K", "A", 2) };
            Assert.Throws<ArgumentException>(() => CulletRecall.Evaluate(Bulk, rows, Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => CulletRecall.Evaluate(Bulk, Array.Empty<Share>(), new[] { "A", "A" }));
        }

        [Test]
        public void RejectsMissingListsAndIds()
        {
            var ids = Array.Empty<string>();
            Assert.Throws<ArgumentNullException>(() => CulletRecall.Evaluate(Bulk, null, ids));
            Assert.Throws<ArgumentNullException>(() => CulletRecall.Evaluate(Bulk, Array.Empty<Share>(), null));
            Assert.Throws<ArgumentException>(() => CulletRecall.Evaluate(Bulk, new[] { new Share(null, "A", 1) }, ids));
            Assert.Throws<ArgumentException>(() => CulletRecall.Evaluate(Bulk, new[] { new Share("K", " ", 1) }, ids));
            Assert.Throws<ArgumentException>(() => CulletRecall.Evaluate(Bulk, Array.Empty<Share>(), new[] { "" }));
        }

        [Test]
        public void RejectsNonPositiveShares()
        {
            var ids = new[] { "A" };
            Assert.Throws<ArgumentOutOfRangeException>(() => CulletRecall.Evaluate(Bulk, new[] { new Share("K", "A", 0) }, ids));
            Assert.Throws<ArgumentOutOfRangeException>(() => CulletRecall.Evaluate(Bulk, new[] { new Share("K", "A", -1) }, ids));
        }

        [Test]
        public void ChecksTripAndReportOverflow()
        {
            var ids = new[] { "A" };
            var max = new Share("K", "A", long.MaxValue);
            Assert.AreEqual(long.MaxValue, CulletRecall.Evaluate(Bulk, new[] { max }, ids).Report.HeldGrams);
            Assert.Throws<OverflowException>(() => CulletRecall.Evaluate(Bulk, new[] { max, new Share("K", "B", 1) }, ids));
            Assert.Throws<OverflowException>(() => CulletRecall.Evaluate(Bulk, new[] { max, new Share("X", "A", 1) }, ids));
            var mixed = new[] { new Share("K", "B", long.MaxValue - 1), new Share("K", "A", 1), new Share("X", "A", 1) };
            Assert.Throws<OverflowException>(() => CulletRecall.Evaluate(Bulk, mixed, ids));
        }
    }
}
