using NUnit.Framework;
using Game.Gameplay;
using Model = Game.Gameplay.BerryReturnLoad;
using Stack = Game.Gameplay.BerryReturnLoad.Stack;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic counts and masses.
    public class B8215Tests
    {
        private const F Ready = F.Pallets | F.Refrigeration;

        [Test]
        public void PairBeatsLargestAtExactMass()
        {
            var stacks = new[] { new Stack("x", 8), new Stack("b", 6), new Stack("a", 4) };
            var result = Model.Select(Ready, stacks, 20, 200, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Model.Outcome.Success, result.Status);
            Assert.AreEqual(10L, result.Load.Pallets);
            Assert.AreEqual(200L, result.Load.MassGrams);
            CollectionAssert.AreEqual(new[] { "a", "b" }, result.Load.StackIds);
            CollectionAssert.AreEqual(new[] { "x" }, Model.Select(Ready, stacks, 20, 200, 1).Load.StackIds);
        }

        [Test]
        public void TieAcrossCountsIsOrdinalAndRepeatable()
        {
            var stacks = new[] { new Stack("a", 6), new Stack("Z", 4), new Stack("A", 2), new Stack("B", 4) };
            for (int i = 0; i < 2; i++)
            {
                var load = Model.Select(Ready, stacks, 1, 6, 2).Load;
                CollectionAssert.AreEqual(new[] { "A", "B" }, load.StackIds);
                Assert.AreEqual("a", stacks[0].Id);
            }
            System.Array.Reverse(stacks);
            CollectionAssert.AreEqual(new[] { "A", "B" }, Model.Select(Ready, stacks, 1, 6, 2).Load.StackIds);
        }

        [TestCase(19, 1)]
        [TestCase(20, 0)]
        [TestCase(0, 1)]
        public void NoWholeStackFits(int grams, int slots)
        {
            var result = Model.Select(Ready, new[] { new Stack("x", 2) }, 10, grams, slots);
            Assert.AreEqual(Model.Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Load);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            foreach (F? features in new F?[] { null, (F)8, F.None, F.Pallets, F.Refrigeration })
            {
                var result = Model.Select(features, null, 0, -1, -1);
                Assert.AreEqual(features == null || features == (F)8
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible, result.Fit);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.Load);
            }
        }

        [Test]
        public void InvalidDefinitionsAndRanges()
        {
            var x = new Stack("x", 2);
            Invalid(null);
            Invalid(new[] { x, x });
            Invalid(new[] { default(Stack) });
            Invalid(new[] { new Stack(" ", 1) });
            Invalid(new[] { new Stack(" x", 1) });
            Invalid(new[] { new Stack("x", 0) });
            Invalid(new[] { new Stack("x", -1) });
            Invalid(new[] { x }, 0);
            Invalid(new[] { x }, 1, -1);
            Invalid(new[] { x }, 1, 2, -1);
            Invalid(new[] { x }, long.MaxValue);
        }

        private static void Invalid(Stack[] stacks, long grams = 1, long limit = 1, int slots = 1)
        {
            var result = Model.Select(Ready, stacks, grams, limit, slots);
            Assert.AreEqual(Model.Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Load);
        }

        [Test]
        public void LargeLimitsDoNotWrapOrReuseStacks()
        {
            var stacks = new[] { new Stack("a", int.MaxValue), new Stack("A", int.MaxValue) };
            var load = Model.Select(Ready, stacks, 1, long.MaxValue, int.MaxValue).Load;
            Assert.AreEqual(2L * int.MaxValue, load.Pallets);
            CollectionAssert.AreEqual(new[] { "A", "a" }, load.StackIds);
        }
    }
}
