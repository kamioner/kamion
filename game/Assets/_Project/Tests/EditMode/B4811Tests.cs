using System;
using Game.Gameplay;
using NUnit.Framework;
using Item = Game.Gameplay.CandleGlass.Item;

namespace Game.Tests.EditMode
{
    public class B4811Tests
    {
        // WORKING_VALUE: sample manifest, reports and thresholds.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void DuplicateDoesNotReachThresholdAndHeldIncludesIntactItems()
        {
            var items = new[] { new Item("z", "B"), new Item("b", "A"), new Item("A", "A"),
                new Item("a", "A"), new Item("Z", "B"), new Item("C", "b") };
            var reports = new[] { "z", "b", "z", "A" };
            var original = (Item[])items.Clone();
            var result = CandleGlass.Inspect(Pallets, items, reports, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { "C", "Z" }, result.Inspection.Released);
            CollectionAssert.AreEqual(new[] { "A", "a", "b" }, result.Inspection.Held);
            CollectionAssert.AreEqual(new[] { "z" }, result.Inspection.Rejected);
            CollectionAssert.AreEqual(original, items);
            CollectionAssert.AreEqual(new[] { "z", "b", "z", "A" }, reports);
        }

        [Test]
        public void AboveThresholdCanLeaveNothingToRelease()
        {
            var result = CandleGlass.Inspect(Pallets, new[] { new Item("2", "K"), new Item("1", "K") },
                new[] { "2", "1" }, 1).Inspection;
            CollectionAssert.AreEqual(new[] { "1", "2" }, result.Held);
            Assert.IsEmpty(result.Released);
            Assert.IsEmpty(result.Rejected);
        }

        [Test]
        public void NoCracksReleasesAll()
        {
            var result = CandleGlass.Inspect(Pallets, new[] { new Item("x", "K") },
                Array.Empty<string>(), int.MaxValue).Inspection;
            CollectionAssert.AreEqual(new[] { "x" }, result.Released);
            Assert.IsEmpty(result.Held);
            Assert.IsEmpty(result.Rejected);
        }

        [Test]
        public void FitStopsBeforeValidation()
        {
            var unknown = CandleGlass.Inspect(null, null, null, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Inspection);
            var incompatible = CandleGlass.Inspect(CargoFit.Feature.None, null, null, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Inspection);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void NonPositiveThreshold(int threshold)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CandleGlass.Inspect(Pallets, Array.Empty<Item>(), Array.Empty<string>(), threshold));
        }

        [Test]
        public void MissingCollections()
        {
            Assert.Throws<ArgumentNullException>(() => CandleGlass.Inspect(Pallets, null, Array.Empty<string>(), 1));
            Assert.Throws<ArgumentNullException>(() => CandleGlass.Inspect(Pallets, Array.Empty<Item>(), null, 1));
        }

        [TestCase("", "K", "x")]
        [TestCase("x", " ", "x")]
        [TestCase("x", "K", null)]
        [TestCase("x", "K", " ")]
        [TestCase("x", "K", "X")]
        public void InvalidIds(string id, string carton, string report)
        {
            Assert.Throws<ArgumentException>(() =>
                CandleGlass.Inspect(Pallets, new[] { new Item(id, carton) }, new[] { report }, 1));
        }

        [TestCase("K")]
        [TestCase("L")]
        public void DuplicateDefinition(string carton)
        {
            Assert.Throws<ArgumentException>(() => CandleGlass.Inspect(Pallets,
                new[] { new Item("x", "K"), new Item("x", carton) }, Array.Empty<string>(), 1));
        }
    }
}
