using System;
using Game.Gameplay;
using NUnit.Framework;
using Order = Game.Gameplay.CandleQuota.Order;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic orders in whole cartons.
    public class B4806Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(7, 5, 3, 2, 4, 2, 1, 0)]
        [TestCase(2, 1, 1, 1, 0, 1, 1, 0)]
        [TestCase(4, 0, 0, 0, 0, 0, 0, 4)]
        [TestCase(8, 1, 0, 3, 1, 0, 3, 4)]
        [TestCase(0, 3, 2, 1, 0, 0, 0, 0)]
        [TestCase(6, 3, 2, 1, 3, 2, 1, 0)]
        [TestCase(int.MaxValue, int.MaxValue, int.MaxValue, 0, 1073741823, 1073741824, 0, 0)]
        public void Shares(int supply, int a, int b, int c, int x, int y, int z, int left)
        {
            var orders = new[] { new Order("a", a), new Order("A", b), new Order("Z", c) };
            var original = (Order[])orders.Clone();
            var trip = CandleQuota.Allocate(Pallets | CargoFit.Feature.Refrigeration, supply, orders);
            Assert.AreEqual(CargoFit.Verdict.Compatible, trip.Status);
            var result = trip.Distribution;
            Assert.AreEqual(x, result.Allocations["a"]);
            Assert.AreEqual(y, result.Allocations["A"]);
            Assert.AreEqual(z, result.Allocations["Z"]);
            Assert.AreEqual(left, result.Remaining);
            CollectionAssert.AreEqual(original, orders);
        }

        [Test]
        public void EmptyOrdersKeepSupply()
        {
            var result = CandleQuota.Allocate(Pallets, 3, Array.Empty<Order>()).Distribution;
            Assert.AreEqual(0, result.Allocations.Count);
            Assert.AreEqual(3, result.Remaining);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)9, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void BlockedBeforeCalculation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var trip = CandleQuota.Allocate(declared, -1, null);
            Assert.AreEqual(expected, trip.Status);
            Assert.IsNull(trip.Distribution);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("A")]
        public void InvalidOrDuplicateId(string id)
        {
            Assert.Throws<ArgumentException>(() => CandleQuota.Allocate(Pallets, 0,
                new[] { new Order("A", 0), new Order(id, 1) }));
        }

        [Test]
        public void InvalidQuantitiesOrMissingOrders()
        {
            Assert.Throws<ArgumentNullException>(() => CandleQuota.Allocate(Pallets, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CandleQuota.Allocate(Pallets, -1, Array.Empty<Order>()));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CandleQuota.Allocate(Pallets, 0, new[] { new Order("A", -1) }));
        }
    }
}
