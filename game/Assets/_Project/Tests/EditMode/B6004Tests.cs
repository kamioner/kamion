using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BilliardPocketStock;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic orders and recipes.
    public class B6004Tests
    {
        [TestCase(10, 21, 3, 3, 4, 9, 0, 0)]
        [TestCase(5, 11, 4, 2, 1, 3, 3, 5)]
        [TestCase(2, 16, 4, 1, 0, 12, 6, 0)]
        [TestCase(8, 3, 4, 0, 8, 3, 0, 13)]
        [TestCase(8, 16, 4, 4, 0, 0, 0, 0)]
        [TestCase(8, 16, 0, 0, 8, 16, 0, 0)]
        public void PacksWholeTables(int side, int corner, int limit, int count,
            int leftSide, int leftCorner, int missingSide, int missingCorner)
        {
            var stock = new Pockets(side, corner);
            var recipe = new Pockets(2, 4);
            var flags = Feature.Pallets | Feature.Refrigeration;
            var result = Pack("A", stock, recipe, limit, flags);
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(count, result.Packages);
            Assert.AreEqual(new Pockets(leftSide, leftCorner), result.Remaining);
            Assert.AreEqual(missingSide, result.MissingSide);
            Assert.AreEqual(missingCorner, result.MissingCorner);
            Assert.AreEqual(result, Pack("A", stock, recipe, limit, flags));
        }

        [Test]
        public void WidensDemandBeforeMultiplication()
        {
            const int max = int.MaxValue;
            var result = Pack("B", default, new Pockets(max, 1), max, Feature.Pallets);
            Assert.AreEqual(4611686014132420609L, result.MissingSide);
            Assert.AreEqual(max, result.MissingCorner);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        public void BlockedTripKeepsStock(Feature? declared, Verdict expected)
        {
            var stock = new Pockets(5, 11);
            var result = Pack("C", stock, new Pockets(2, 4), 4, declared);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(0, result.Packages);
            Assert.AreEqual(stock, result.Remaining);
            Assert.AreEqual(0L, result.MissingSide);
            Assert.AreEqual(0L, result.MissingCorner);
        }

        [TestCase(-1, 0, 1, 1, 1)]
        [TestCase(0, -1, 1, 1, 1)]
        [TestCase(0, 0, 0, 1, 1)]
        [TestCase(0, 0, 1, -1, 1)]
        [TestCase(0, 0, 1, 1, -1)]
        public void RejectsInvalidCounts(int side, int corner, int a, int b, int limit)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Pack("D", new Pockets(side, corner), new Pockets(a, b), limit, Feature.Pallets));
        }

        [Test]
        public void RejectsBlankId()
        {
            Assert.Throws<ArgumentException>(() =>
                Pack(" ", default, new Pockets(1, 1), 1, Feature.Pallets));
        }
    }
}
