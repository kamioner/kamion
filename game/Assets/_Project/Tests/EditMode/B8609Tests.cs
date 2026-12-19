using System;
using NUnit.Framework;
using Game.Gameplay;
using Entry = Game.Gameplay.LibraryRunSeal.Entry;
using static Game.Gameplay.LibraryRunSeal;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional crate and seal IDs.
    public class B8609Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ReceiptPreservesReadingOrderAndSortsMissingIds()
        {
            var manifest = new[] { new Entry("z", "1"), new Entry("A", "2"),
                new Entry("B", "3"), new Entry("D", "4"), new Entry("C", "5") };
            var readings = new[] { new Entry("D", "4"), new Entry("a", "2"),
                new Entry("C", "x"), new Entry("B", "3") };
            var receipt = Compare(Pallets | CargoFit.Feature.Refrigeration, manifest, readings);
            Assert.AreEqual(CargoFit.Verdict.Compatible, receipt.Status);
            CollectionAssert.AreEqual(new[] { "D", "B" }, receipt.Result.Matched);
            CollectionAssert.AreEqual(new[] { "C" }, receipt.Result.Tampered);
            CollectionAssert.AreEqual(new[] { "A", "z" }, receipt.Result.Missing);
            CollectionAssert.AreEqual(new[] { "a" }, receipt.Result.Foreign);
        }

        [Test]
        public void SwappedSealsCompromiseBothCrates()
        {
            var result = Compare(Pallets, new[] { new Entry("A", "1"), new Entry("B", "2") },
                new[] { new Entry("B", "1"), new Entry("A", "2") }).Result;
            CollectionAssert.AreEqual(new[] { "B", "A" }, result.Tampered);
            Assert.IsEmpty(result.Matched);
            Assert.IsEmpty(result.Missing);
            Assert.IsEmpty(result.Foreign);
        }

        [Test]
        public void InvalidDataIsRejected()
        {
            var empty = Array.Empty<Entry>();
            var duplicate = new[] { new Entry("A", "1"), new Entry("A", "2") };
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, empty, null));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, duplicate, empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, empty, duplicate));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { new Entry(" ", "1") }, empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, empty, new[] { new Entry("A", null) }));
        }

        [Test]
        public void UnknownStopsBeforeValidation()
        {
            var receipt = Compare(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, receipt.Status);
            Assert.IsNull(receipt.Result);
        }

        [Test]
        public void IncompatibleStopsBeforeValidation()
        {
            var receipt = Compare(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, receipt.Status);
            Assert.IsNull(receipt.Result);
        }

        [Test]
        public void RepeatedComparisonLeavesInputsIntact()
        {
            var manifest = new[] { new Entry("Z", "p"), new Entry("A", "q") };
            var readings = new[] { new Entry("Z", "P"), new Entry("X", "q") };
            var originalManifest = manifest.Clone();
            var originalReadings = readings.Clone();
            var first = Compare(Pallets, manifest, readings).Result;
            var second = Compare(Pallets, manifest, readings).Result;
            CollectionAssert.AreEqual(new[] { "Z" }, first.Tampered);
            CollectionAssert.AreEqual(first.Matched, second.Matched);
            CollectionAssert.AreEqual(first.Tampered, second.Tampered);
            CollectionAssert.AreEqual(first.Missing, second.Missing);
            CollectionAssert.AreEqual(first.Foreign, second.Foreign);
            Assert.AreEqual(originalManifest, manifest);
            Assert.AreEqual(originalReadings, readings);
        }
    }
}
