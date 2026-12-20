using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BrassMouthpiecePairs;

namespace Game.Tests.EditMode
{
    public class B10902Tests
    {
        // WORKING_VALUE — fikcyjne dane przeglądu.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MatchesByBothKeysWithoutReorderingInput()
        {
            var mouths = new[] { new Item("u", 10, "A"), new Item("B", 12, "A"), new Item("U", 10, "A") };
            var mutes = new[] { new Item("t", 10, "A"), new Item("Z", 11, "A"),
                new Item("T", 12, "A"), new Item("A", 12, "A") };
            var first = Match(Pallets, mouths, mutes);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(2, first.Value.CompleteSets);
            CollectionAssert.AreEqual(new[] { ("B", "A"), ("U", "t") }, first.Value.Pairs);
            CollectionAssert.AreEqual(new[] { "u" }, first.Value.RemainingMouthpieces);
            CollectionAssert.AreEqual(new[] { "T", "Z" }, first.Value.RemainingMutes);
            var repeat = Match(Pallets, mouths, mutes).Value;
            CollectionAssert.AreEqual(first.Value.Pairs, repeat.Pairs);
            CollectionAssert.AreEqual(first.Value.RemainingMouthpieces, repeat.RemainingMouthpieces);
            CollectionAssert.AreEqual(first.Value.RemainingMutes, repeat.RemainingMutes);
            CollectionAssert.AreEqual(new[] { "u", "B", "U" }, Array.ConvertAll(mouths, x => x.Id));
            CollectionAssert.AreEqual(new[] { "t", "Z", "T", "A" }, Array.ConvertAll(mutes, x => x.Id));
        }

        [Test]
        public void SameCaliberDifferentFinish()
        {
            var result = Match(Pallets, new[] { new Item("U", 10, "A") },
                new[] { new Item("T", 10, "B") }).Value;
            Assert.AreEqual(0, result.CompleteSets);
            CollectionAssert.AreEqual(new[] { "U" }, result.RemainingMouthpieces);
            CollectionAssert.AreEqual(new[] { "T" }, result.RemainingMutes);
        }

        [Test]
        public void InvalidInventory()
        {
            var empty = Array.Empty<Item>();
            var one = new[] { new Item("X", 1, "A") };
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, null, empty));
            Assert.Throws<ArgumentException>(() => Match(Pallets, one, one));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Item(" ", 1, "A") }, empty));
            Assert.Throws<ArgumentException>(() => Match(Pallets, empty, new[] { new Item("T", 1, null) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(Pallets, empty, new[] { new Item("T", 0, "A") }));
        }

        [Test]
        public void ChecksPalletsBeforeInventory()
        {
            var unknown = Match(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Value);
            var incompatible = Match(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Value);
        }
    }
}
