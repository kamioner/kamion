using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VeloPartsSwap;
using static Game.Gameplay.VeloPartsSwap.Branch;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: przykładowe identyfikatory i odczyty.
    public class B7211Tests
    {
        private static readonly Entry[] Empty = Array.Empty<Entry>();

        [Test]
        public void CorrectsBothWaysAndKeepsFirstScanOrder()
        {
            var manifest = new[] { new Entry("a", A), new Entry("b", B), new Entry("c", B),
                new Entry("z", B), new Entry("d", A), new Entry("M", A), new Entry("K", B) };
            var scans = new[] { new Entry("z", A), new Entry("x", B), new Entry("b", B),
                new Entry("d", B), new Entry("a", A), new Entry("c", A), new Entry("X", A),
                new Entry("z", A), new Entry("x", B) };
            var originalManifest = (Entry[])manifest.Clone();
            var originalScans = (Entry[])scans.Clone();

            for (int run = 0; run < 2; run++)
            {
                var outcome = Check(Pallets | Refrigeration, manifest, scans);
                Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Status);
                CollectionAssert.AreEqual(new[] { "z", "c" }, outcome.Result.AToB);
                CollectionAssert.AreEqual(new[] { "d" }, outcome.Result.BToA);
                CollectionAssert.AreEqual(new[] { "K", "M" }, outcome.Result.Missing);
                CollectionAssert.AreEqual(new[] { "x", "X" }, outcome.Result.Foreign);
                CollectionAssert.AreEqual(originalManifest, manifest);
                CollectionAssert.AreEqual(originalScans, scans);
            }
        }

        [Test]
        public void NoScansLeavesAllIdsMissingInOrdinalOrder()
        {
            var plan = Check(Pallets, new[] { new Entry("a", A), new Entry("Z", B) }, Empty).Result;
            CollectionAssert.AreEqual(new[] { "Z", "a" }, plan.Missing);
            Assert.IsEmpty(plan.AToB);
            Assert.IsEmpty(plan.BToA);
            Assert.IsEmpty(plan.Foreign);
        }

        [Test]
        public void EmptyManifestOnlyReportsForeign()
        {
            var plan = Check(Pallets, Empty, new[] { new Entry("x", A) }).Result;
            CollectionAssert.AreEqual(new[] { "x" }, plan.Foreign);
            Assert.IsEmpty(plan.Missing);
            Assert.IsEmpty(plan.AToB);
            Assert.IsEmpty(plan.BToA);
        }

        [Test]
        public void RejectsConflictingLocationsEvenForForeignIds()
        {
            var scans = new[] { new Entry("x", A), new Entry("x", B) };
            Assert.Throws<ArgumentException>(() => Check(Pallets, Empty, scans));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { scans[0] }, scans));
        }

        [Test]
        public void RejectsDuplicateDefinitions()
        {
            var item = new Entry("x", B);
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { item, item }, Empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { item, new Entry("x", A) }, Empty));
        }

        [Test]
        public void RejectsInvalidInputs()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, Empty, null));
            foreach (string id in new[] { null, "", " ", " x", "x " })
            {
                var invalid = new[] { new Entry(id, A) };
                Assert.Throws<ArgumentException>(() => Check(Pallets, invalid, Empty));
                Assert.Throws<ArgumentException>(() => Check(Pallets, Empty, invalid));
            }
            var unknown = new[] { new Entry("x", (Branch)int.MaxValue) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, unknown, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, Empty, unknown));
        }

        [Test]
        public void ChecksVehicleBeforeReadingInputs()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)(-1), None, LooseBulk })
            {
                var outcome = Check(declared, null, null);
                var expected = declared == None || declared == LooseBulk
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown;
                Assert.AreEqual(expected, outcome.Status);
                Assert.IsNull(outcome.Result);
            }
        }
    }
}
