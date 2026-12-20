using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BirdingTripodPairs;
using static Game.Gameplay.BirdingTripodPairs.Kind;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B10702Tests
    {
        // WORKING_VALUE — fictional inventory, one ID per unit.
        private static Item[] Stock() => new[]
        {
            new Item("T2", Tripod, 6.35m, 5000),
            new Item("b", BallHead, 6.35m, 5000),
            new Item("T3", Tripod, 9.525m, 5000),
            new Item("Z", FluidHead, 6.35m, 5000),
            new Item("T1", Tripod, 6.35m, 5000),
            new Item("c", FluidHead, 6.35m, 5000),
            new Item("a", BallHead, 6.35m, 5000)
        };

        [Test]
        public void MaximumAndEveryRemainder()
        {
            var match = Match(Pallets | Refrigeration, Stock());
            Assert.AreEqual(CargoFit.Verdict.Compatible, match.Status);
            var result = match.Inventory;
            Assert.AreEqual(2, result.CompleteSets);
            Assert.AreEqual(new[] { ("T1", "Z"), ("T2", "a") }, result.Pairs);
            Assert.AreEqual(new[] { "T3" }, result.SpareTripods);
            Assert.AreEqual(new[] { "b" }, result.SpareBallHeads);
            Assert.AreEqual(new[] { "c" }, result.SpareFluidHeads);
        }

        [Test]
        public void SameThreadDifferentCapacity()
        {
            var result = Match(Pallets, new[]
            {
                new Item("T", Tripod, 6.35m, 5000),
                new Item("H", FluidHead, 6.35m, 5001)
            }).Inventory;
            Assert.AreEqual(0, result.CompleteSets);
            Assert.AreEqual(new[] { "T" }, result.SpareTripods);
            Assert.AreEqual(new[] { "H" }, result.SpareFluidHeads);
        }

        [Test]
        public void OneHeadShortAcrossClasses()
        {
            var result = Match(Pallets, new[]
            {
                new Item("B", Tripod, 8m, int.MaxValue),
                new Item("A", Tripod, 8m, int.MaxValue),
                new Item("H", BallHead, 8m, int.MaxValue),
                new Item("I", BallHead, 9m, int.MaxValue)
            }).Inventory;
            Assert.AreEqual(new[] { ("A", "H") }, result.Pairs);
            Assert.AreEqual(new[] { "B" }, result.SpareTripods);
            Assert.AreEqual(new[] { "I" }, result.SpareBallHeads);
        }

        [Test]
        public void GatePrecedesInventoryValidation()
        {
            var unknown = Match(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Inventory);
            var incompatible = Match(None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Inventory);
        }

        [Test]
        public void InvalidInventory()
        {
            var item = Stock()[0];
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, null));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { item, item }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Item(" ", Tripod, 8m, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(Pallets, new[] { new Item("x", Tripod, 0m, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(Pallets, new[] { new Item("x", Tripod, 8m, -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(Pallets, new[] { new Item("x", (Kind)99, 8m, 1) }));
        }

        [Test]
        public void RepeatableWithoutMutatingInput()
        {
            var items = Stock();
            var first = Match(Pallets, items).Inventory;
            Assert.AreEqual(Stock(), items);
            Array.Reverse(items);
            var second = Match(Pallets, items).Inventory;
            Assert.AreEqual(first.Pairs, second.Pairs);
            Assert.AreEqual(first.SpareTripods, second.SpareTripods);
            Assert.AreEqual(first.SpareBallHeads, second.SpareBallHeads);
            Assert.AreEqual(first.SpareFluidHeads, second.SpareFluidHeads);
        }
    }
}
