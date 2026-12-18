using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ExhibitCradles;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All fixtures are WORKING_VALUE.
    public class B2912Tests
    {
        [Test]
        public void MatchesLongestFirstWithShortestSufficientCradle()
        {
            var result = Match(Feature.Pallets,
                new[] { new Item("S", "A", 40), new Item("L", "A", 90), new Item("M", "B", 80) },
                new[] { new Item("z", "A", 95), new Item("b", "B", 90),
                    new Item("a", "A", 95), new Item("s", "A", 40), new Item("x", "A", 110) });
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(3, result.Pairs.Count);
            Assert.AreEqual(("L", "a"), result.Pairs[0]);
            Assert.AreEqual(("M", "b"), result.Pairs[1]);
            Assert.AreEqual(("S", "s"), result.Pairs[2]);
            Assert.AreEqual(0, result.Missing.Count);
        }

        [Test]
        public void NeverReusesSingleCradle()
        {
            var result = Match(Feature.Pallets,
                new[] { new Item("B", "A", 50), new Item("A", "A", 50) },
                new[] { new Item("only", "A", 50) });
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Assert.AreEqual(1, result.Pairs.Count);
            Assert.AreEqual(("A", "only"), result.Pairs[0]);
            Assert.AreEqual(1, result.Missing.Count);
            Assert.AreEqual("B", result.Missing[0]);
        }

        [Test]
        public void HandlesLimitsAndContinuesAfterShortage()
        {
            var result = Match(Feature.Pallets,
                new[] { new Item("zero", "A", 0), new Item("max", "A", long.MaxValue) },
                new[] { new Item("wrong", "a", long.MaxValue), new Item("short", "A", long.MaxValue - 1) });
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Assert.AreEqual("max", result.Missing[0]);
            Assert.AreEqual(("zero", "short"), result.Pairs[0]);
        }

        [Test]
        public void RejectsInvalidInputBeforeMatching()
        {
            var valid = new Item("V", "A", 1);
            var one = new[] { valid };
            Assert.AreEqual(Outcome.InvalidInput, Match(Feature.Pallets, null, one).Status);
            Assert.AreEqual(Outcome.InvalidInput, Match(Feature.Pallets, one, new[] { valid, valid }).Status);
            foreach (var bad in new[] { new Item(" ", "A", 1), new Item("X", "", 1), new Item("X", "A", -1) })
            {
                var result = Match(Feature.Pallets, new[] { valid, bad }, one);
                Assert.AreEqual(Outcome.InvalidInput, result.Status);
                Assert.AreEqual(0, result.Pairs.Count);
                Assert.AreEqual(0, result.Missing.Count);
            }
        }

        [Test]
        public void ChecksDeclarationBeforeInputs()
        {
            Assert.AreEqual(Outcome.Unknown, Match(null, null, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Match(Feature.None, null, null).Status);
            Assert.AreEqual(Outcome.InvalidInput, Match(Feature.Pallets, null, null).Status);
        }
    }
}
