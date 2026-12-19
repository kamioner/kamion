using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BookRelayScanRoute;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic codes and branch IDs.
    public sealed class B7410Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Entry A => new Entry("1", "A");
        private static Entry B => new Entry("2", "B");

        [Test]
        public void CorrectInScanOrder()
        {
            var run = Check(Pallets | CargoFit.Feature.Refrigeration, new[] { A, B }, new[] { B, A });
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Verdict);
            Assert.AreEqual(2, run.Result.Receipts.Count);
            Assert.AreEqual(B, run.Result.Receipts[0].Scan);
            Assert.AreEqual(Outcome.Correct, run.Result.Receipts[0].Status);
            Assert.AreEqual(Outcome.Correct, run.Result.Receipts[1].Status);
            Assert.AreEqual(0, run.Result.Missing.Count);
        }

        [Test]
        public void SwapAndRescan()
        {
            var scans = new[] { new Entry("2", "A"), new Entry("1", "B"), A };
            var report = Check(Pallets, new[] { A, B }, scans).Result;
            Assert.AreEqual(Outcome.WrongBranch, report.Receipts[0].Status);
            Assert.AreEqual("B", report.Receipts[0].ExpectedBranchId);
            Assert.AreEqual(Outcome.WrongBranch, report.Receipts[1].Status);
            Assert.AreEqual("A", report.Receipts[1].ExpectedBranchId);
            Assert.AreEqual(Outcome.Duplicate, report.Receipts[2].Status);
            Assert.AreEqual(A, report.Receipts[2].Scan);
            Assert.AreEqual(0, report.Missing.Count);
        }

        [Test]
        public void UnknownAndRepeatedCodesCannotFillGaps()
        {
            var other = new Entry("x", "B");
            var absent = new Entry("X", "A");
            var report = Check(Pallets, new[] { A, absent }, new[] { other, A, A, other }).Result;
            Assert.AreEqual(Outcome.UnknownCode, report.Receipts[0].Status);
            Assert.IsNull(report.Receipts[0].ExpectedBranchId);
            Assert.AreEqual(Outcome.Duplicate, report.Receipts[2].Status);
            Assert.AreEqual(Outcome.Duplicate, report.Receipts[3].Status);
            Assert.AreEqual(1, report.Missing.Count);
            Assert.AreEqual(absent, report.Missing[0]);
        }

        [Test]
        public void EmptyScansAndOrdinalMissing()
        {
            var lower = new Entry("a", "A");
            var upper = new Entry("Z", "A");
            var report = Check(Pallets, new[] { lower, upper }, Array.Empty<Entry>()).Result;
            Assert.AreEqual(0, report.Receipts.Count);
            Assert.AreEqual(upper, report.Missing[0]);
            Assert.AreEqual(lower, report.Missing[1]);
        }

        [Test]
        public void NoOperationWithoutPalletCapability()
        {
            var unknown = Check(null, new[] { A }, new[] { A });
            var invalid = Check((CargoFit.Feature)(-1), new[] { A }, new[] { A });
            var unsuitable = Check(CargoFit.Feature.None, new[] { A }, new[] { A });
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Verdict);
            Assert.IsNull(invalid.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, unsuitable.Verdict);
            Assert.IsNull(unsuitable.Result);
        }

        [Test]
        public void RejectMalformedData()
        {
            var ok = new[] { A };
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, ok));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, ok, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Array.Empty<Entry>(), ok));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { A, A }, ok));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { A, new Entry("1", "B") }, ok));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { default(Entry) }, ok));
            Assert.Throws<ArgumentException>(() => Check(Pallets, ok, new[] { new Entry(" ", "A") }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, ok, new[] { new Entry("1", "A ") }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { new Entry("1", null) }, ok));
        }

        [Test]
        public void RepeatableIndependentSnapshots()
        {
            var manifest = new[] { B, A };
            var scans = new[] { new Entry("1", "a"), A };
            var first = Check(Pallets, manifest, scans).Result;
            var second = Check(Pallets, manifest, scans).Result;
            Assert.AreEqual(B, manifest[0]);
            Assert.AreEqual("a", scans[0].BranchId);
            Assert.AreEqual(Outcome.WrongBranch, first.Receipts[0].Status);
            Assert.AreEqual(first.Receipts[0], second.Receipts[0]);
            Assert.AreEqual(first.Receipts[1], second.Receipts[1]);
            Assert.AreEqual(first.Missing[0], second.Missing[0]);
            manifest[0] = A;
            scans[0] = B;
            Assert.AreEqual(B, first.Missing[0]);
            Assert.AreEqual("a", first.Receipts[0].Scan.BranchId);
        }
    }
}
