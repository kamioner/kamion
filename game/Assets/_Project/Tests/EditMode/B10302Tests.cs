using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.MarketGarlandPairs;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional market inventory.
    public class B10302Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PoolsMatchingLotsAndKeepsKindsSeparate()
        {
            var lots = new[] { new Lot("d", 3000, "A", 3), new Lot("c", 2000, "a", 1),
                new Lot("b", 2000, "A", 5), new Lot("a", 2000, "A", 1) };
            var before = (Lot[])lots.Clone();
            var result = Calculate(Pallets, lots);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(4L, result.Inventory.Pairs);
            Assert.AreEqual(3, result.Inventory.Kinds.Count);
            Assert.AreEqual((2000, "A", 3L, 0L), result.Inventory.Kinds[0]);
            Assert.AreEqual((2000, "a", 0L, 1L), result.Inventory.Kinds[1]);
            Assert.AreEqual((3000, "A", 1L, 1L), result.Inventory.Kinds[2]);
            CollectionAssert.AreEqual(before, lots);
            Array.Reverse(lots);
            CollectionAssert.AreEqual(result.Inventory.Kinds, Calculate(Pallets, lots).Inventory.Kinds);
        }

        [Test]
        public void DifferentConnectorsOrLengthsCannotFormAPair()
        {
            var result = Calculate(Pallets, new[] { new Lot("x", 2000, "A", 1),
                new Lot("y", 2000, "B", 1), new Lot("z", 2001, "A", 1) }).Inventory;
            Assert.AreEqual(0L, result.Pairs);
            Assert.AreEqual((2000, "A", 0L, 1L), result.Kinds[0]);
            Assert.AreEqual((2000, "B", 0L, 1L), result.Kinds[1]);
            Assert.AreEqual((2001, "A", 0L, 1L), result.Kinds[2]);
        }

        [Test]
        public void ChecksVehicleBeforeInventory()
        {
            var unknown = Calculate(null, null);
            var incompatible = Calculate(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Inventory);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Inventory);
        }

        [Test]
        public void RejectsInvalidLots()
        {
            var lot = new Lot("x", 1, "A", 1);
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { lot, lot }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Lot(" ", 1, "A", 1) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Lot("x", 1, null, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { new Lot("x", 0, "A", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { new Lot("x", 1, "A", -1) }));
        }

        [Test]
        public void DetectsBothOverflowPaths()
        {
            var max = new Lot("x", 1, "A", long.MaxValue);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, new[] { max, new Lot("y", 1, "A", 1) }));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, new[] { max,
                new Lot("y", 2, "A", long.MaxValue), new Lot("z", 3, "A", 4) }));
        }
    }
}
