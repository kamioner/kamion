using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.NewsprintQuota;

namespace Game.Tests.EditMode
{
    public sealed class B4004Tests
    {
        // WORKING_VALUE: synthetic orders and stock.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void LargestRemaindersWinWithoutChangingInput()
        {
            var input = new[] { new Order("1", "C", 2), new Order("2", "A", 5), new Order("3", "B", 3) };
            var before = (Order[])input.Clone();
            var result = Allocate(Pallets, 7, input);
            Assert.AreEqual(Status.Allocated, result.Decision);
            Assert.AreEqual(4, result.ByPoint["A"]);
            Assert.AreEqual(2, result.ByPoint["B"]);
            Assert.AreEqual(1, result.ByPoint["C"]);
            for (int i = 0; i < input.Length; i++)
                Assert.AreEqual(before[i], input[i]);
        }

        [Test]
        public void TieUsesOrdinalPointIdAfterCombiningEvents()
        {
            var input = new[] { new Order("1", "a", 2), new Order("2", "Z", 1), new Order("3", "Z", 1) };
            var result = Allocate(Pallets, 1, input);
            Assert.AreEqual(2, result.ByPoint.Count);
            Assert.AreEqual(1, result.ByPoint["Z"]);
            Assert.AreEqual(0, result.ByPoint["a"]);
        }

        [Test]
        public void EmptyAndZeroDemandNeedNoDivision()
        {
            var empty = Allocate(Pallets, 5, new Order[0]);
            Assert.AreEqual(Status.Allocated, empty.Decision);
            Assert.AreEqual(0, empty.ByPoint.Count);
            var zero = Allocate(Pallets, 5, new[] { new Order("1", "A", 0) });
            Assert.AreEqual(Status.Allocated, zero.Decision);
            Assert.AreEqual(0, zero.ByPoint["A"]);
        }

        [Test]
        public void StockSweepConservesCopiesWithinDemand()
        {
            var input = new[] { new Order("1", "A", 0), new Order("2", "B", 3), new Order("3", "C", 8) };
            for (int stock = 0; stock <= 12; stock++)
            {
                var plan = Allocate(Pallets, stock, input).ByPoint;
                int total = 0;
                foreach (var order in input)
                {
                    int copies = plan[order.PointId];
                    Assert.IsTrue(copies >= 0 && copies <= order.Copies);
                    total += copies;
                }
                Assert.AreEqual(System.Math.Min(stock, 11), total);
            }
        }

        [Test]
        public void NumeratorCanExceedInt64()
        {
            const int max = int.MaxValue;
            var input = new[] { new Order("1", "A", max), new Order("2", "A", max),
                new Order("3", "A", max), new Order("4", "B", max) };
            var plan = Allocate(Pallets, max, input).ByPoint;
            Assert.AreEqual(1610612735, plan["A"]);
            Assert.AreEqual(536870912, plan["B"]);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Allocate(null, -1, null);
            var incompatible = Allocate(CargoFit.Feature.None, -1, null);
            Assert.AreEqual(Status.Unknown, unknown.Decision);
            Assert.AreEqual(0, unknown.ByPoint.Count);
            Assert.AreEqual(Status.Incompatible, incompatible.Decision);
            Assert.AreEqual(0, incompatible.ByPoint.Count);
        }

        [Test]
        public void InvalidDataNeverReturnsPartialAllocation()
        {
            var order = new Order("1", "A", 1);
            foreach (var result in new[] {
                Allocate(Pallets, -1, new[] { order }),
                Allocate(Pallets, 1, null),
                Allocate(Pallets, 1, new[] { order, new Order("1", "B", 2) }),
                Allocate(Pallets, 1, new[] { new Order("", "A", 1) }),
                Allocate(Pallets, 1, new[] { new Order("1", " ", 1) }),
                Allocate(Pallets, 0, new[] { new Order("1", "A", -1) }) })
            {
                Assert.AreEqual(Status.InvalidData, result.Decision);
                Assert.AreEqual(0, result.ByPoint.Count);
            }
        }
    }
}
