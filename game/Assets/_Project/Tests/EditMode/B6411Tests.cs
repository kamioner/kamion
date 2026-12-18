using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.EditionSplit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic shop orders in whole cartons.
    public class B6411Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(7, 5, 3, 2, 4, 2, 1, 0)]
        [TestCase(2, 1, 1, 1, 0, 1, 1, 0)]
        [TestCase(4, 0, 0, 0, 0, 0, 0, 4)]
        [TestCase(12, 5, 3, 2, 5, 3, 2, 2)]
        [TestCase(0, 5, 3, 2, 0, 0, 0, 0)]
        [TestCase(10, 5, 3, 2, 5, 3, 2, 0)]
        [TestCase(int.MaxValue, int.MaxValue, int.MaxValue, 0, 1073741823, 1073741824, 0, 0)]
        public void SplitsInInputOrder(int stock, int z, int a, int b, int az, int aa, int ab, int free)
        {
            var orders = new[] { new Order("z", z), new Order("A", a), new Order("B", b) };
            var before = orders.ToArray();
            var result = Allocate(stock, orders, Pallets | CargoFit.Feature.Refrigeration);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var rows = result.Split.Allocations;
            CollectionAssert.AreEqual(new[] { "z", "A", "B" }, rows.Select(x => x.Id));
            CollectionAssert.AreEqual(new[] { az, aa, ab }, rows.Select(x => x.Assigned));
            CollectionAssert.AreEqual(new[] { z - az, a - aa, b - ab }, rows.Select(x => x.Unfulfilled));
            Assert.AreEqual(free, result.Split.FreeStock);
            CollectionAssert.AreEqual(rows, Allocate(stock, orders, Pallets).Split.Allocations);
            CollectionAssert.AreEqual(before, orders);
        }

        [Test]
        public void EmptyListLeavesStockFree()
        {
            var split = Allocate(3, Array.Empty<Order>(), Pallets).Split;
            Assert.IsEmpty(split.Allocations);
            Assert.AreEqual(3, split.FreeStock);
        }

        [Test]
        public void OrdinalTieIsIndependentOfInputOrder()
        {
            var orders = new[] { new Order("a", 1), new Order("Z", 1) };
            foreach (var input in new[] { orders, orders.Reverse().ToArray() })
                Assert.AreEqual("Z", Allocate(1, input, Pallets).Split.Allocations.Single(x => x.Assigned == 1).Id);
        }

        [TestCase(-1, CargoFit.Verdict.Unknown)]
        [TestCase(9, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void BlockedCourse(int flags, CargoFit.Verdict expected)
        {
            CargoFit.Feature? declared = flags < 0 ? (CargoFit.Feature?)null : (CargoFit.Feature)flags;
            var result = Allocate(1, new[] { new Order("A", 1) }, declared);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Split);
        }

        [Test]
        public void RejectsInvalidData()
        {
            Assert.Throws<ArgumentNullException>(() => Allocate(1, null, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(-1, Array.Empty<Order>(), Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(0, new[] { new Order("A", -1) }, Pallets));
            foreach (string id in new[] { null, "", " ", " A", "A" })
                Assert.Throws<ArgumentException>(() => Allocate(1, new[] { new Order("A", 1), new Order(id, 0) }, Pallets));
        }
    }
}
