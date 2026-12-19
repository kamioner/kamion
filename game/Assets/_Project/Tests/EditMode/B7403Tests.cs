using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BookRelayLoanSplit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic orders for one title.
    public class B7403Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(0, 0, 0, 0)]
        [TestCase(1, 1, 0, 0)]
        [TestCase(4, 1, 2, 1)]
        [TestCase(7, 1, 3, 3)]
        [TestCase(8, 1, 3, 3)]
        public void RoundsSkipFilledBranches(int stock, int first, int second, int third)
        {
            var orders = new[] { new Order("a", 3), new Order("Z", 3), new Order("A", 1) };
            var result = Split(stock, orders, Pallets | CargoFit.Feature.Refrigeration);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var rows = result.Allocations;
            Assert.AreEqual(3, rows.Count);
            Check(rows[0], "A", first, 1 - first);
            Check(rows[1], "Z", second, 3 - second);
            Check(rows[2], "a", third, 3 - third);
            Assert.AreEqual("a", orders[0].BranchId);
            Array.Reverse(orders);
            CollectionAssert.AreEqual(rows, Split(stock, orders, Pallets).Allocations);
            CollectionAssert.AreEqual(rows, Split(stock, orders, Pallets).Allocations);
        }

        static void Check(Allocation row, string id, int assigned, int missing)
        {
            Assert.AreEqual(id, row.BranchId);
            Assert.AreEqual(assigned, row.Assigned);
            Assert.AreEqual(missing, row.Missing);
        }

        [Test]
        public void LargeDemandDoesNotOverflow()
        {
            const int max = int.MaxValue;
            var rows = Split(max, new[] { new Order("A", max), new Order("B", max) }, Pallets).Allocations;
            Check(rows[0], "A", max / 2 + 1, max / 2);
            Check(rows[1], "B", max / 2, max / 2 + 1);
        }

        [Test]
        public void EmptyAndZeroDemand()
        {
            Assert.IsEmpty(Split(1, Array.Empty<Order>(), Pallets).Allocations);
            Check(Split(1, new[] { new Order("A", 0) }, Pallets).Allocations[0], "A", 0, 0);
        }

        [Test]
        public void TransportGate()
        {
            var orders = new[] { new Order("A", 1) };
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = Split(1, orders, feature);
                Assert.AreEqual(feature == CargoFit.Feature.None
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, result.Status);
                Assert.IsNull(result.Allocations);
            }
        }

        [Test]
        public void RejectsInvalidInput()
        {
            var order = new Order("A", 1);
            Assert.Throws<ArgumentNullException>(() => Split(1, null, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Split(-1, new[] { order }, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Split(1, new[] { new Order("A", -1) }, Pallets));
            Assert.Throws<ArgumentException>(() => Split(0, new[] { order, order }, null));
            foreach (string id in new[] { null, "", " ", " A", "A " })
                Assert.Throws<ArgumentException>(() => Split(1, new[] { new Order(id, 1) }, Pallets));
        }
    }
}
