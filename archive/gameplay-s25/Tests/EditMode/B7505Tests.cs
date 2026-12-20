using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ClockDialWeights;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic masses in grams.
    public sealed class B7505Tests
    {
        private static readonly Drive First = new Drive("Z", 5, 9);
        private static readonly Drive Second = new Drive("A", 5, 5);
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void LeavesSharedMinimumForRestrictedDrive()
        {
            var weights = new[] { new Weight("a", 5), new Weight("b", 9) };
            var result = Select(Pallets | Feature.LooseBulk, First, Second, weights);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("b", result.Selection.Value.First.Id);
            Assert.AreEqual("a", result.Selection.Value.Second.Id);
            Assert.AreEqual(14L, result.Selection.Value.TotalG);
        }

        [Test]
        public void UsesLightestReserveAndSkipsOutliers()
        {
            var weights = new[] { new Weight("x", 4), new Weight("b", 7),
                new Weight("a", 5), new Weight("c", 6), new Weight("y", 10) };
            var pair = Select(Pallets, Second, First, weights).Selection.Value;
            Assert.AreEqual("a", pair.First.Id);
            Assert.AreEqual("c", pair.Second.Id);
            Assert.AreEqual(11L, pair.TotalG);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutReorderingInput()
        {
            var weights = new[] { new Weight("a", 5), new Weight("Z", 5), new Weight("A", 5) };
            var original = (Weight[])weights.Clone();
            for (int i = 0; i < 2; i++)
            {
                var pair = Select(Pallets, First, Second, weights).Selection.Value;
                Assert.AreEqual("A", pair.First.Id);
                Assert.AreEqual("Z", pair.Second.Id);
                CollectionAssert.AreEqual(original, weights);
                System.Array.Reverse(weights);
                System.Array.Reverse(original);
            }
        }

        [Test]
        public void WidensBeforeAdding()
        {
            var drive = new Drive("M", 1, int.MaxValue);
            var pair = Select(Pallets, drive, new Drive("N", 1, int.MaxValue),
                new[] { new Weight("a", int.MaxValue), new Weight("b", int.MaxValue) });
            Assert.AreEqual(2L * int.MaxValue, pair.Selection.Value.TotalG);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)9, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        public void GatePrecedesValidation(Feature? declared, Verdict expected)
        {
            var result = Select(declared, default, default, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Selection);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void NoDistinctPair(int count)
        {
            var weights = new[] { new Weight("x", 5), new Weight("y", 10) };
            System.Array.Resize(ref weights, count);
            var result = Select(Pallets, First, Second, weights);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Selection);
        }

        [TestCase(" ", 1, 2)]
        [TestCase("A", 1, 2)]
        [TestCase("D", 0, 1)]
        [TestCase("D", 2, 1)]
        public void InvalidDrive(string id, int min, int max)
        {
            var result = Select(Pallets, new Drive(id, min, max), Second, new Weight[0]);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Selection);
        }

        [TestCase(null, 1)]
        [TestCase(" ", 1)]
        [TestCase("x", 10)]
        [TestCase("z", 0)]
        [TestCase("z", -1)]
        public void InvalidEvenAfterValidPair(string id, int mass)
        {
            var result = Select(Pallets, First, Second,
                new[] { new Weight("x", 5), new Weight("y", 6), new Weight(id, mass) });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Selection);
        }

        [Test]
        public void MissingInventory()
        {
            var result = Select(Pallets, First, Second, null);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Selection);
        }
    }
}
