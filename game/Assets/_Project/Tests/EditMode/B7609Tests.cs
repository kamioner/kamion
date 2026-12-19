using System;
using Game.Gameplay;
using NUnit.Framework;
using Splitter = Game.Gameplay.PuzzleDepotSplit;
using Order = Game.Gameplay.PuzzleDepotSplit.Order;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic orders for one edition.
    public class B7609Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void LargestRemaindersPreserveInput()
        {
            var orders = new[] { new Order("A", 5), new Order("B", 3), new Order("C", 2) };
            var result = Splitter.Allocate(7, orders, Pallets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(0, result.Split.FreeStock);
            Assert.AreEqual(3, result.Split.Allocations.Count);
            Assert.AreEqual(new Order("A", 4), result.Split.Allocations[0]);
            Assert.AreEqual(new Order("B", 2), result.Split.Allocations[1]);
            Assert.AreEqual(new Order("C", 1), result.Split.Allocations[2]);
            Assert.AreEqual(new Order("A", 5), orders[0]);
            Assert.AreEqual(new Order("B", 3), orders[1]);
            Assert.AreEqual(new Order("C", 2), orders[2]);
        }

        [Test]
        public void EqualRemaindersUseOrdinalIdEvenAtIntLimit()
        {
            var orders = new[] { new Order("a", int.MaxValue), new Order("Z", int.MaxValue) };
            var result = Splitter.Allocate(int.MaxValue, orders, Pallets).Split;
            Assert.AreEqual(new Order("a", 1073741823), result.Allocations[0]);
            Assert.AreEqual(new Order("Z", 1073741824), result.Allocations[1]);
            Assert.AreEqual(0, result.FreeStock);
        }

        [Test]
        public void ZeroDemandLeavesStockFree()
        {
            var result = Splitter.Allocate(4, new[] { new Order("A", 0) }, Pallets).Split;
            Assert.AreEqual(4, result.FreeStock);
            Assert.AreEqual(0, result.Allocations[0].Cartons);
            Assert.AreEqual(4, Splitter.Allocate(4, Array.Empty<Order>(), Pallets).Split.FreeStock);
        }

        [Test]
        public void SurplusStopsAtDemand()
        {
            var orders = new[] { new Order("A", 2), new Order("B", 0) };
            var result = Splitter.Allocate(9, orders, Pallets).Split;
            Assert.AreEqual(7, result.FreeStock);
            Assert.AreEqual(2, result.Allocations[0].Cartons);
            Assert.AreEqual(0, result.Allocations[1].Cartons);
        }

        [Test]
        public void ZeroStockIsValid()
        {
            var result = Splitter.Allocate(0, new[] { new Order("A", 2) }, Pallets).Split;
            Assert.AreEqual(0, result.FreeStock);
            Assert.AreEqual(0, result.Allocations[0].Cartons);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var a = new Order("A", 1);
            Assert.Throws<ArgumentNullException>(() => Splitter.Allocate(1, null, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Splitter.Allocate(-1, new[] { a }, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Splitter.Allocate(1, new[] { new Order("A", -1) }, Pallets));
            Assert.Throws<ArgumentException>(() => Splitter.Allocate(1, new[] { a, a }, Pallets));
            Assert.Throws<ArgumentException>(() => Splitter.Allocate(1, new[] { default(Order) }, Pallets));
            Assert.Throws<ArgumentException>(() => Splitter.Allocate(1, new[] { new Order(" ", 1) }, Pallets));
        }

        [Test]
        public void MissingDeclarationHasNoSplit()
        {
            var result = Splitter.Allocate(1, new[] { new Order("A", 1) }, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Split);
        }

        [Test]
        public void MissingPalletSupportHasNoSplit()
        {
            var result = Splitter.Allocate(1, new[] { new Order("A", 1) }, CargoFit.Feature.Refrigeration);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Split);
        }
    }
}
