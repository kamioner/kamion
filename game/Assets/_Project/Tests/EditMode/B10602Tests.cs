using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.SquashGripPairs;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament inventory.
    public class B10602Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesOrdinalLotsAndPreservesInput()
        {
            var lots = new[]
            {
                new Lot("a", Part.Wrap, 2, 0.6m, 4),
                new Lot("Z", Part.Wrap, 2, 0.60m, 2),
                new Lot("C", Part.Cap, 2, 0.6m, 5),
                new Lot("D", Part.Cap, 3, 0.7m, 3),
                new Lot("E", Part.Wrap, 3, 0.7m, 1)
            };
            var before = (Lot[])lots.Clone();
            var first = Match(Pallets, lots);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(6L, first.Value.CompletePairs);
            CollectionAssert.AreEqual(new[] { ("C", 0), ("D", 2), ("E", 0), ("Z", 0), ("a", 1) },
                first.Value.Leftovers);
            CollectionAssert.AreEqual(before, lots);
            Array.Reverse(before);
            var repeat = Match(Pallets, before);
            Assert.AreEqual(first.Value.CompletePairs, repeat.Value.CompletePairs);
            CollectionAssert.AreEqual(first.Value.Leftovers, repeat.Value.Leftovers);
        }

        [Test]
        public void OneMissingCapCannotBeSubstituted()
        {
            var result = Match(Pallets, new[]
            {
                new Lot("A", Part.Wrap, 2, 0.6m, 1),
                new Lot("B", Part.Cap, 2, 0.61m, 1),
                new Lot("C", Part.Cap, 3, 0.6m, 1)
            }).Value;
            Assert.AreEqual(0L, result.CompletePairs);
            CollectionAssert.AreEqual(new[] { ("A", 1), ("B", 1), ("C", 1) }, result.Leftovers);
        }

        [Test]
        public void ChecksPalletsBeforeInventory()
        {
            var unknown = Match(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Value);
            var incompatible = Match(CargoFit.Feature.Refrigeration, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Value);
        }

        [Test]
        public void RejectsMalformedInventory()
        {
            var lot = new Lot("A", Part.Cap, 1, 1m, 1);
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, null));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { lot, lot }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Lot(" ", Part.Wrap, 1, 1m, 1) }));
            foreach (var bad in new[]
            {
                new Lot("B", (Part)9, 1, 1m, 1),
                new Lot("B", Part.Cap, 0, 1m, 1),
                new Lot("B", Part.Wrap, 1, 0m, 1),
                new Lot("B", Part.Wrap, 1, 1m, -1)
            })
                Assert.Throws<ArgumentOutOfRangeException>(() => Match(Pallets, new[] { bad }));
        }

        [Test]
        public void CountsBeyondIntRangeWithoutExpandingLots()
        {
            var result = Match(Pallets, new[]
            {
                new Lot("A", Part.Cap, 1, 1m, int.MaxValue),
                new Lot("B", Part.Cap, 1, 1m, 2),
                new Lot("C", Part.Wrap, 1, 1m, int.MaxValue),
                new Lot("D", Part.Wrap, 1, 1m, 1)
            }).Value;
            Assert.AreEqual(1L + int.MaxValue, result.CompletePairs);
            CollectionAssert.AreEqual(new[] { ("A", 0), ("B", 1), ("C", 0), ("D", 0) }, result.Leftovers);
        }
    }
}
