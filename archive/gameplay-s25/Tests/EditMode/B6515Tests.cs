using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CinemaMargin;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic route and prices.
    public class B6515Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CountsOnlyUniqueConfirmationsAndPreservesInputs()
        {
            var stops = new[] { new Stop("A", 500), new Stop("a", 250), new Stop("B", 900) };
            var ids = new[] { "a", "A", "a" };
            var first = Calculate(Pallets | CargoFit.Feature.Refrigeration, stops, ids, 1500, 301, 50);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            var result = first.Margin.Value;
            Assert.AreEqual(750, result.FreightGr);
            Assert.AreEqual(452, result.FuelGr);
            Assert.AreEqual(50, result.ParkingGr);
            Assert.AreEqual(248, result.NetGr);
            Assert.AreEqual(first, Calculate(Pallets | CargoFit.Feature.Refrigeration, stops, ids, 1500, 301, 50));
            CollectionAssert.AreEqual(new[] { "a", "A", "a" }, ids);
            CollectionAssert.AreEqual(new[] { new Stop("A", 500), new Stop("a", 250), new Stop("B", 900) }, stops);
        }

        [TestCase(499, 0)]
        [TestCase(500, 1)]
        [TestCase(501, 1)]
        [TestCase(2500, 3)]
        public void RoundsOnceAndAllowsLoss(long ml, long cost)
        {
            var result = Calculate(Pallets, Array.Empty<Stop>(), Array.Empty<string>(), ml, 1, 7).Margin.Value;
            Assert.AreEqual(cost, result.FuelGr);
            Assert.AreEqual(-cost - 7, result.NetGr);
        }

        [Test]
        public void NoMarginWithoutConfirmedFit()
        {
            var stops = new[] { new Stop("A", 500) };
            var ids = new[] { "A" };
            var unknown = Calculate(null, stops, ids, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Margin);
            var unsupported = Calculate((CargoFit.Feature)8, stops, ids, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Margin);
            var missing = Calculate(CargoFit.Feature.None, stops, ids, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Margin);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var stops = new[] { new Stop("A", 1) };
            var ids = new[] { "A" };
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, ids, 0, 0, 0));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, stops, null, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Calculate(null, new[] { stops[0], stops[0] }, ids, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Stop(" ", 1) }, Array.Empty<string>(), 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, stops, new[] { "B" }, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { new Stop("A", -1) }, ids, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, stops, ids, -1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, stops, ids, 0, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, stops, ids, 0, 0, -1));
        }

        [Test]
        public void ChecksFinalRangesWithoutPrematureOverflow()
        {
            const long max = long.MaxValue;
            var stops = new[] { new Stop("A", max), new Stop("B", 1) };
            var ids = Array.Empty<string>();
            Assert.AreEqual(max, Calculate(Pallets, stops, ids, max, 1000, 0).Margin.Value.FuelGr);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, stops, ids, max, 1001, 0));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, stops, ids, max, 1000, 2));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, stops, new[] { "A", "B" }, 0, 0, 0));
        }
    }
}
