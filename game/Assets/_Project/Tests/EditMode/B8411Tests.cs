using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MicrofilmReceipt;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional branch manifests and scan sequences.
    public sealed class B8411Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CompleteDeliveryInDifferentOrder()
        {
            var receipt = Evaluate(Pallets | CargoFit.Feature.Refrigeration,
                new[] { "01", "1" }, new[] { "1", "01" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, receipt.Status);
            Assert.IsEmpty(receipt.Result.Missing);
            Assert.IsEmpty(receipt.Result.Foreign);
            Assert.IsEmpty(receipt.Result.RepeatIndices);
        }

        [Test]
        public void RepeatedForeignScanOnlyAddsAnIndex()
        {
            var result = Evaluate(Pallets, new[] { "A", "B" },
                new[] { "Z", "A", "Z", "C", "A", "Z", "C" }).Result;
            CollectionAssert.AreEqual(new[] { "B" }, result.Missing);
            CollectionAssert.AreEqual(new[] { "Z", "C" }, result.Foreign);
            CollectionAssert.AreEqual(new[] { 2, 4, 5, 6 }, result.RepeatIndices);
        }

        [Test]
        public void EmptyScansOrManifestAreValid()
        {
            var empty = Array.Empty<string>();
            var absent = Evaluate(Pallets, new[] { "a", "Z" }, empty).Result;
            CollectionAssert.AreEqual(new[] { "Z", "a" }, absent.Missing);
            Assert.IsEmpty(absent.Foreign);
            Assert.IsEmpty(absent.RepeatIndices);
            var extra = Evaluate(Pallets, empty, new[] { "X", "X" }).Result;
            Assert.IsEmpty(extra.Missing);
            CollectionAssert.AreEqual(new[] { "X" }, extra.Foreign);
            CollectionAssert.AreEqual(new[] { 1 }, extra.RepeatIndices);
        }

        [Test]
        public void InvalidDataRejectsTheWholeReceipt()
        {
            var ids = new[] { "A" };
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, null, ids));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, ids, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { "A", "A" }, ids));
            foreach (string bad in new[] { null, "", "  " })
            {
                Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { bad }, ids));
                Assert.Throws<ArgumentException>(() => Evaluate(Pallets, ids, new[] { "A", bad }));
            }
        }

        [Test]
        public void CargoVerdictPrecedesInputValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, Pallets | (CargoFit.Feature)8 })
            {
                var unknown = Evaluate(feature, null, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
                Assert.IsNull(unknown.Result);
            }
            var incompatible = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void OrdinalComparisonIsRepeatableAndLeavesInputsIntact()
        {
            var expected = new[] { "a", "B", "A" };
            var scans = new[] { "b", "A", "A" };
            for (int run = 0; run < 2; run++)
            {
                var result = Evaluate(Pallets, expected, scans).Result;
                CollectionAssert.AreEqual(new[] { "B", "a" }, result.Missing);
                CollectionAssert.AreEqual(new[] { "b" }, result.Foreign);
                CollectionAssert.AreEqual(new[] { 2 }, result.RepeatIndices);
            }
            CollectionAssert.AreEqual(new[] { "a", "B", "A" }, expected);
            CollectionAssert.AreEqual(new[] { "b", "A", "A" }, scans);
        }
    }
}
