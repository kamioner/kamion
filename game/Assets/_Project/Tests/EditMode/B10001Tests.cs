using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Stone = Game.Gameplay.CurlingStonePairs.Stone;

namespace Game.Tests.EditMode
{
    public class B10001Tests
    {
        // WORKING_VALUE: fictional tournament inventory, masses and tolerances in grams.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GroupsByColorAndHandleWithoutChangingInput()
        {
            var stones = new[]
            {
                new Stone("f", "red", "Y", 19004),
                new Stone("b", "blue", "X", 19004),
                new Stone("e", "red", "X", 19004),
                new Stone("a", "blue", "X", 19001),
                new Stone("c", "blue", "X", 19008),
                new Stone("d", "red", "X", 19002)
            };
            var result = CurlingStonePairs.Match(stones, 3, Pallets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Colors.Count);
            var blue = result.Colors[0];
            var red = result.Colors[1];
            Assert.AreEqual("blue", blue.Color);
            Assert.AreEqual((stones[3], stones[1]), blue.Pairs.Single());
            Assert.AreEqual(stones[4], blue.Leftovers.Single());
            Assert.AreEqual("red", red.Color);
            Assert.AreEqual((stones[5], stones[2]), red.Pairs.Single());
            Assert.AreEqual(stones[0], red.Leftovers.Single());
            Assert.AreEqual("fbeacd", string.Concat(stones.Select(s => s.Id)));
        }

        [Test]
        public void IncludesExactLimitAndRejectsOneGramBeyond()
        {
            var stones = new[] { new Stone("a", "r", "x", 1), new Stone("b", "r", "x", long.MaxValue) };
            var exact = CurlingStonePairs.Match(stones, long.MaxValue - 1, Pallets).Colors.Single();
            Assert.AreEqual((stones[0], stones[1]), exact.Pairs.Single());
            Assert.AreEqual(0, exact.Leftovers.Count);
            var over = CurlingStonePairs.Match(stones, long.MaxValue - 2, Pallets).Colors.Single();
            Assert.AreEqual(0, over.Pairs.Count);
            Assert.AreEqual(2, over.Leftovers.Count);
        }

        [Test]
        public void NeverMixesColorsOrHandles()
        {
            var stones = new[] { new Stone("a", "r", "x", 10), new Stone("b", "r", "y", 10),
                new Stone("c", "b", "x", 10) };
            var colors = CurlingStonePairs.Match(stones, 0, Pallets).Colors;
            Assert.AreEqual(0, colors.Sum(c => c.Pairs.Count));
            Assert.AreEqual(1, colors[0].Leftovers.Count);
            Assert.AreEqual(2, colors[1].Leftovers.Count);
        }

        [Test]
        public void OrdinalTiesRepeatAcrossPermutations()
        {
            var stones = new[] { new Stone("a", "r", "x", 10), new Stone("Z", "r", "x", 10),
                new Stone("A", "r", "x", 10) };
            foreach (var batch in new[] { stones, stones.Reverse().ToArray(), stones })
            {
                var color = CurlingStonePairs.Match(batch, 0, Pallets).Colors.Single();
                Assert.AreEqual((stones[2], stones[1]), color.Pairs.Single());
                Assert.AreEqual(stones[0], color.Leftovers.Single());
            }
        }

        [Test]
        public void SkipsIsolatedStoneAndMaximizesPairCount()
        {
            var stones = new[] { new Stone("a", "r", "x", 1), new Stone("b", "r", "x", 10),
                new Stone("c", "r", "x", 13), new Stone("d", "r", "x", 14), new Stone("e", "r", "x", 17) };
            var color = CurlingStonePairs.Match(stones, 3, Pallets).Colors.Single();
            Assert.AreEqual(2, color.Pairs.Count);
            Assert.AreEqual(stones[0], color.Leftovers.Single());
        }

        [Test]
        public void ChecksPalletsBeforeValidation()
        {
            var unknown = CurlingStonePairs.Match(null, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Colors);
            var blocked = CurlingStonePairs.Match(null, -1, CargoFit.Feature.Refrigeration);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Colors);
        }

        [Test]
        public void RejectsMalformedInventory()
        {
            var a = new Stone("a", "r", "x", 1);
            Assert.Throws<ArgumentNullException>(() => CurlingStonePairs.Match(null, 0, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => CurlingStonePairs.Match(new[] { a }, -1, Pallets));
            Assert.Throws<ArgumentException>(() => CurlingStonePairs.Match(new[] { a, new Stone("a", "b", "y", 2) }, 0, Pallets));
            Assert.Throws<ArgumentException>(() => CurlingStonePairs.Match(new[] { new Stone(" ", "r", "x", 1) }, 0, Pallets));
            Assert.Throws<ArgumentException>(() => CurlingStonePairs.Match(new[] { new Stone("a", null, "x", 1) }, 0, Pallets));
            Assert.Throws<ArgumentException>(() => CurlingStonePairs.Match(new[] { new Stone("a", "r", "", 1) }, 0, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => CurlingStonePairs.Match(new[] { new Stone("a", "r", "x", 0) }, 0, Pallets));
        }
    }
}
