using System;
using Game.Gameplay;
using NUnit.Framework;
using Item = Game.Gameplay.IcefishRodPairs.Item;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional equipment IDs and length classes in mm.
    public class B10802Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MatchesMaximumAndReportsBothSurpluses()
        {
            var rods = new[] { new Item("r3", "A", 400), new Item("r2", "B", 400),
                new Item("r1", "A", 400), new Item("r4", "A", 401) };
            var reels = new[] { new Item("k3", "B", 400), new Item("k2", "A", 400),
                new Item("k1", "B", 400), new Item("k4", "A", 401) };
            var (status, result) = IcefishRodPairs.Match(Pallets, rods, reels);
            Assert.AreEqual(CargoFit.Verdict.Compatible, status);
            Assert.IsTrue(result.CanMakeSet);
            Assert.AreEqual(3, result.MaximumSets);
            Assert.AreEqual(new[] { ("r1", "k2"), ("r2", "k1"), ("r4", "k4") }, result.Pairs);
            Assert.AreEqual(new[] { rods[0] }, result.UnpairedRods);
            Assert.AreEqual(new[] { reels[0] }, result.UnpairedReels);
        }

        [Test]
        public void SameMountOneMillimetreApartCannotPair()
        {
            var rods = new[] { new Item("r", "A", 400) };
            var reels = new[] { new Item("k", "A", 401) };
            var result = IcefishRodPairs.Match(Pallets, rods, reels).Value;
            Assert.IsFalse(result.CanMakeSet);
            Assert.AreEqual(0, result.MaximumSets);
            Assert.AreEqual(rods, result.UnpairedRods);
            Assert.AreEqual(reels, result.UnpairedReels);
        }

        [Test]
        public void GatePrecedesInventoryValidation()
        {
            var unknown = IcefishRodPairs.Match(null, null, null);
            var blocked = IcefishRodPairs.Match(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Value);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Value);
        }

        [Test]
        public void RejectsInvalidInventory()
        {
            var empty = Array.Empty<Item>();
            var item = new Item("r", "A", 400);
            Assert.Throws<ArgumentNullException>(() => IcefishRodPairs.Match(Pallets, null, empty));
            Assert.Throws<ArgumentException>(() => IcefishRodPairs.Match(Pallets, new[] { item }, new[] { item }));
            Assert.Throws<ArgumentException>(() => IcefishRodPairs.Match(Pallets, new[] { default(Item) }, empty));
            Assert.Throws<ArgumentException>(() => IcefishRodPairs.Match(Pallets, empty, new[] { new Item("k", " ", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => IcefishRodPairs.Match(Pallets, new[] { new Item("r", "A", 0) }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => IcefishRodPairs.Match(Pallets, empty, new[] { new Item("k", "A", -1) }));
        }

        [Test]
        public void OrdinalOrderIsRepeatableWithoutEditingInputs()
        {
            var rods = new[] { new Item("a", "M", int.MaxValue), new Item("Z", "M", int.MaxValue) };
            var reels = new[] { new Item("z", "M", int.MaxValue), new Item("K", "M", int.MaxValue) };
            var beforeRods = (Item[])rods.Clone();
            var beforeReels = (Item[])reels.Clone();
            var first = IcefishRodPairs.Match(Pallets, rods, reels).Value;
            var second = IcefishRodPairs.Match(Pallets, rods, reels).Value;
            Assert.AreEqual(new[] { ("Z", "K"), ("a", "z") }, first.Pairs);
            Assert.AreEqual(first.Pairs, second.Pairs);
            Assert.AreEqual(beforeRods, rods);
            Assert.AreEqual(beforeReels, reels);
            Assert.IsEmpty(first.UnpairedRods);
            Assert.IsEmpty(first.UnpairedReels);
        }
    }
}
