using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BowlingResurfaceLoad;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample requests, limits and slot counts.
    public class B6713Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SelectsOldestBelowLimitWithoutChangingRequests()
        {
            var requests = new[]
            {
                new Ball("new", 0, 0), new Ball("limit", 3, 100),
                new Ball("middle", 1, 20), new Ball("above", 4, 200),
                new Ball("old", 2, 60)
            };
            var original = (Ball[])requests.Clone();
            var result = Select(Pallets | CargoFit.Feature.Refrigeration, requests, 3, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { "old", "middle" }, result.SelectedIds);
            CollectionAssert.AreEqual(result.SelectedIds, Select(Pallets, requests, 3, 2).SelectedIds);
            CollectionAssert.AreEqual(original, requests);
        }

        [Test]
        public void BreaksTieAtCutoffByOrdinalId()
        {
            var a = new Ball("a", 0, 5);
            var z = new Ball("Z", 0, 5);
            CollectionAssert.AreEqual(new[] { "Z" }, Select(Pallets, new[] { a, z }, 1, 1).SelectedIds);
            CollectionAssert.AreEqual(new[] { "Z" }, Select(Pallets, new[] { z, a }, 1, 1).SelectedIds);
        }

        [Test]
        public void HandlesMaximumValuesWithoutSubtractionOrOversizedAllocation()
        {
            var requests = new[] { new Ball("a", 0, 0), new Ball("A", int.MaxValue - 1, long.MaxValue) };
            CollectionAssert.AreEqual(new[] { "A", "a" },
                Select(Pallets, requests, int.MaxValue, int.MaxValue).SelectedIds);
        }

        [TestCase(1, 0)]
        [TestCase(0, 1)]
        public void NoCapacityOrZeroLimitReturnsEmptySelection(int limit, int slots)
        {
            var result = Select(Pallets, new[] { new Ball("A", 0, 1) }, limit, slots);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsEmpty(result.SelectedIds);
        }

        [Test]
        public void EmptyQueueReturnsEmptySelection()
        {
            Assert.IsEmpty(Select(Pallets, Array.Empty<Ball>(), 1, 1).SelectedIds);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible)]
        public void BlocksCourse(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Select(declared, new[] { new Ball("A", 0, 1) }, 1, 1);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.SelectedIds);
        }

        [Test]
        public void ValidatesEvenExcludedRequestsWithoutSlots()
        {
            var duplicates = new[] { new Ball("A", 0, 1), new Ball("A", 1, 0) };
            Assert.Throws<ArgumentException>(() => Select(Pallets, duplicates, 1, 0));
            Assert.Throws<ArgumentException>(() => Select(Pallets, new[] { default(Ball) }, 1, 0));
            Assert.Throws<ArgumentException>(() => Select(Pallets, new[] { new Ball(" ", 0, 0) }, 1, 0));
            Assert.Throws<ArgumentNullException>(() => Select(Pallets, null, 1, 0));
        }

        [TestCase(-1, 0, 1, 1)]
        [TestCase(0, -1, 1, 1)]
        [TestCase(0, 0, -1, 1)]
        [TestCase(0, 0, 1, -1)]
        public void RejectsNegativeValues(int count, int wait, int limit, int slots)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Select(Pallets, new[] { new Ball("A", count, wait) }, limit, slots));
        }
    }
}
