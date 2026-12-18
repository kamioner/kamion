using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LaneEmptyNest;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs, quantities and dimensions are synthetic.
    public sealed class B5713Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PreservesTypeOrderAndRepeatsWithoutChangingInput()
        {
            var input = new[] { new Batch("z", 7, 300, 50), new Batch("A", 5, 200, 20) };
            var original = input.ToArray();
            var first = Check(Pallets, input, 400, 4);
            var second = Check(Pallets, input, 400, 4);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            Assert.AreEqual(Outcome.Success, first.Status);
            Assert.AreEqual(5L, first.Result.StackCount);
            CollectionAssert.AreEqual(new[] {
                ("z", 3, 400), ("z", 3, 400), ("z", 1, 300),
                ("A", 4, 260), ("A", 1, 200)
            }, first.Result.Stacks);
            CollectionAssert.AreEqual(original, input);
            input[0] = default;
            CollectionAssert.AreEqual(first.Result.Stacks, second.Result.Stacks);
            Assert.AreEqual("z", first.Result.Stacks.First().TypeId);
        }

        [Test]
        public void SingleTooTallRejectsEntireLoad()
        {
            var result = Check(Pallets, new[] { new Batch("a", 1, 400, 20),
                new Batch("A", 1, 401, 20) }, 400, 1);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Result);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void GatePrecedesValidation(int? flags, CargoFit.Verdict expected)
        {
            var result = Check((CargoFit.Feature?)flags, null, 0, 0);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Result);
        }

        [TestCase(null, 1, 200, 10, 400, 4)]
        [TestCase(" ", 1, 200, 10, 400, 4)]
        [TestCase("x", 0, 200, 10, 400, 4)]
        [TestCase("x", 1, -1, 10, 400, 4)]
        [TestCase("x", 1, 200, 0, 400, 4)]
        [TestCase("x", 1, 200, 201, 400, 4)]
        [TestCase("x", 1, 200, 10, 0, 4)]
        [TestCase("x", 1, 200, 10, 400, -1)]
        public void RejectsBadData(string id, int count, int height, int step, int limit, int pieces)
        {
            var result = Check(Pallets, new[] { new Batch(id, count, height, step) }, limit, pieces);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void DuplicateOverridesInfeasibilityAndNullDiffersFromEmpty()
        {
            var batch = new Batch("x", 1, 401, 20);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { batch, batch }, 400, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, null, 400, 1).Status);
            Assert.AreEqual(0L, Check(Pallets, new Batch[0], 400, 1).Result.StackCount);
        }

        [Test]
        public void HandlesMaximumDimensionsAndTotals()
        {
            const int max = int.MaxValue;
            var full = Check(Pallets, new[] { new Batch("a", max, 1, 1) }, max, max);
            Assert.AreEqual(("a", max, max), full.Result.Stacks.Single());
            var many = Check(Pallets, new[] { new Batch("a", max, max, max),
                new Batch("A", max, max, 1) }, max, max);
            Assert.AreEqual(2L * max, many.Result.StackCount);
            Assert.AreEqual(("a", 1, max), many.Result.Stacks.First());
        }
    }
}
