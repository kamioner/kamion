using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BulkLotChoice;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public sealed class B1803Tests
    {
        const Feature Bulk = Feature.LooseBulk;
        static Lot[] Trap() => new[] { new Lot("C", 5, 6), new Lot("A", 6, 5), new Lot("B", 5, 4) };

        [Test]
        public void TakesWholeLotsWithinBothLimitsWithoutSortingInput()
        {
            var lots = Trap();
            var result = Choose(Bulk, lots, 10, 10, 100);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { "B", "C" }, result.Ids);
            Assert.AreEqual(10, result.Kg);
            Assert.AreEqual(10, result.Liters);
            Assert.IsTrue(result.OptimalityProven);
            Assert.AreEqual("C", lots[0].Id);
            CollectionAssert.AreEqual(new[] { "B" }, Choose(Bulk, lots, 10, 4, 100).Ids);
        }

        [Test]
        public void TieUsesOrdinalIdsEvenWithGreaterVolume()
        {
            var lots = new[] { new Lot("a", 10, 9), new Lot("Z", 4, 4), new Lot("b", 6, 6) };
            CollectionAssert.AreEqual(new[] { "Z", "b" }, Choose(Bulk, lots, 10, 10, 100).Ids);
        }

        [Test]
        public void InterruptedSearchKeepsFeasibleChoice()
        {
            var result = Choose(Bulk, Trap(), 10, 10, 2);
            Assert.AreEqual(2, result.NodesVisited);
            Assert.IsFalse(result.OptimalityProven);
            CollectionAssert.AreEqual(new[] { "A" }, result.Ids);
            Assert.AreEqual(6, result.Kg);
            Assert.AreEqual(5, result.Liters);
            Assert.IsFalse(Choose(Bulk, Trap(), 10, 10, 0).OptimalityProven);
        }

        [Test]
        public void ChecksDeclarationBeforeReadingLots()
        {
            var unknown = Choose(null, null, 10, 10, 100);
            var missing = Choose(Feature.None, null, 10, 10, 100);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.AreEqual(Verdict.Incompatible, missing.Status);
            Assert.AreEqual(0, unknown.NodesVisited);
            Assert.AreEqual(0, missing.NodesVisited);
        }

        [Test]
        public void DoesNotOverflowWhenTryingToCombineLots()
        {
            const long m = long.MaxValue;
            var lots = new[] { new Lot("A", 1, 1), new Lot("B", m, m) };
            var result = Choose(Bulk, lots, m, m, 10);
            Assert.AreEqual(m, result.Kg);
            Assert.AreEqual(m, result.Liters);
            CollectionAssert.AreEqual(new[] { "B" }, result.Ids);
        }

        [Test]
        public void RejectsInvalidInputs()
        {
            var a = Trap()[0];
            Assert.Throws<ArgumentNullException>(() => Choose(Bulk, null, 1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(Bulk, Trap(), -1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(Bulk, Trap(), 1, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(Bulk, Trap(), 1, 1, -1));
            Assert.Throws<ArgumentException>(() => Choose(Bulk, new[] { a, a }, 10, 10, 100));
            foreach (var lot in new[] { new Lot(" ", 1, 1), new Lot("A", 0, 1), new Lot("B", 1, -1) })
                Assert.Throws<ArgumentException>(() => Choose(Bulk, new[] { lot }, 10, 10, 100));
        }
    }
}
