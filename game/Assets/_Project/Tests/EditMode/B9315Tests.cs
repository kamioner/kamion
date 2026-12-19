using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RegattaPierWait;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional pier stay and tariff in grosze.
    public class B9315Tests
    {
        const CargoFit.Feature Truck = CargoFit.Feature.Pallets;

        [Test]
        public void ClipsMergesAndDeductsFreeTimeOnce()
        {
            var blocks = new[]
            {
                new Block("Z", 150, 210, true),
                new Block("B", 110, 125, true),
                new Block("A", 90, 120, true),
                new Block("C", 110, 115, true),
                new Block("D", 125, 150, false),
                new Block("E", 180, 190, true)
            };
            var original = (Block[])blocks.Clone();
            var first = Calculate(Truck, 100, 180, blocks, 10, 20, 350, 900);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual((55L, 45L, 3L, 900L), first.Bill.Value);
            Assert.AreEqual(first, Calculate(Truck, 100, 180, blocks, 10, 20, 350, 900));
            CollectionAssert.AreEqual(original, blocks);
        }

        [Test]
        public void ChargesOnlyStartedUnits()
        {
            var blocks = new[] { new Block("A", 0, 60, true) };
            Assert.AreEqual((10L, 0L, 0L, 0L), Calculate(Truck, 0, 10, blocks, 10, 15, 350, 900).Bill.Value);
            Assert.AreEqual((11L, 1L, 1L, 350L), Calculate(Truck, 0, 11, blocks, 10, 15, 350, 900).Bill.Value);
            Assert.AreEqual((25L, 15L, 1L, 350L), Calculate(Truck, 0, 25, blocks, 10, 15, 350, 900).Bill.Value);
            Assert.AreEqual((26L, 16L, 2L, 700L), Calculate(Truck, 0, 26, blocks, 10, 15, 350, 900).Bill.Value);
        }

        [Test]
        public void TouchingStayEndpointsDoesNotCount()
        {
            var blocks = new[] { new Block("a", 0, 10, true), new Block("A", 20, 30, true) };
            Assert.AreEqual((0L, 0L, 0L, 0L), Calculate(Truck, 10, 20, blocks, 0, 1, 1, 1).Bill.Value);
        }

        [Test]
        public void ChecksTruckBeforeBilling()
        {
            var unknown = Calculate(null, 0, 1, null, 0, 1, 1, 1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsFalse(unknown.Bill.HasValue);
            var missing = Calculate(CargoFit.Feature.None, 0, 1, null, 0, 1, 1, 1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsFalse(missing.Bill.HasValue);
        }

        [Test]
        public void RejectsInvalidBlocksAndTariffs()
        {
            var a = new Block("A", 0, 1, true);
            var empty = Array.Empty<Block>();
            Assert.Throws<ArgumentNullException>(() => Calculate(Truck, 0, 1, null, 0, 1, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Truck, 0, 1, new[] { a, a }, 0, 1, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Truck, 0, 1, new[] { new Block(" ", 0, 1, true) }, 0, 1, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Truck, 0, 1, new[] { new Block("B", 2, 2, false) }, 0, 1, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Truck, 1, 1, empty, 0, 1, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Truck, 0, 1, empty, 0, 0, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Truck, 0, 1, empty, 0, 1, 1, -1));
        }

        [Test]
        public void CapsBeforeOverflow()
        {
            const long max = long.MaxValue;
            var blocks = new[] { new Block("A", 0, max, true) };
            Assert.AreEqual((max, max, max, max), Calculate(Truck, 0, max, blocks, 0, 1, max, max).Bill.Value);
            Assert.AreEqual(2L, Calculate(Truck, 0, max, blocks, 0, max - 1, 1, max).Bill.Value.Units);
        }
    }
}
