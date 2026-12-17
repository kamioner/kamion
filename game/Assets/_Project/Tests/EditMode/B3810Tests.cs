using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.OrchardPressGrade;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic samples, weights and thresholds.
    public class B3810Tests
    {
        [Test]
        public void ExactThresholdsAndFractionsBelowThem()
        {
            var input = new[]
            {
                new Batch("a", 10, 10000, 999),
                new Batch("C", 20, 10, 1),
                new Batch("Z", 30, 10000, 999),
                new Batch("D", 40, 10000, 1999),
                new Batch("F", 50, 10, 2),
                new Batch("E", 60, 10, 3)
            };
            var original = (Batch[])input.Clone();
            var result = Evaluate(Feature.Pallets | Feature.Refrigeration, input, 100, 200);
            Assert.AreEqual(Status.Success, result.Outcome);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, result.Accepted.Ids);
            CollectionAssert.AreEqual(new[] { "C", "D" }, result.Recheck.Ids);
            CollectionAssert.AreEqual(new[] { "E", "F" }, result.Rejected.Ids);
            Assert.AreEqual(40L, result.Accepted.Kg);
            Assert.AreEqual(60L, result.Recheck.Kg);
            Assert.AreEqual(110L, result.Rejected.Kg);
            CollectionAssert.AreEqual(original, input);
        }

        [Test]
        public void EndpointThresholdsAndLargeProducts()
        {
            var input = new[]
            {
                new Batch("x", 1, int.MaxValue, 0),
                new Batch("X", long.MaxValue - 1, int.MaxValue, int.MaxValue)
            };
            var result = Evaluate(Feature.Pallets, input, 0, 1000);
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual(0L, result.Accepted.Kg);
            Assert.AreEqual(1L, result.Recheck.Kg);
            Assert.AreEqual(long.MaxValue - 1, result.Rejected.Kg);
        }

        [Test]
        public void AllRejectedIsAValidPartition()
        {
            var result = Evaluate(Feature.Pallets, new[] { new Batch("A", 7, 3, 1) }, 100, 333);
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual(7L, result.Rejected.Kg);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Evaluate(null, null, 0, 0).Outcome);
            Assert.AreEqual(Status.Unknown, Evaluate((Feature)9, null, 0, 0).Outcome);
            Assert.AreEqual(Status.Incompatible, Evaluate(Feature.None, null, 0, 0).Outcome);
            Assert.AreEqual(Status.Incompatible, Evaluate(Feature.LooseBulk, null, 0, 0).Outcome);
            Assert.AreEqual(Status.InvalidData, Evaluate(Feature.Pallets, null, 1, 2).Outcome);
        }

        [Test]
        public void InvalidThresholdsAndEmptyCourse()
        {
            var input = new[] { new Batch("A", 1, 1, 0) };
            Assert.AreEqual(Status.InvalidData, Evaluate(Feature.Pallets, input, -1, 1).Outcome);
            Assert.AreEqual(Status.InvalidData, Evaluate(Feature.Pallets, input, 1, 1001).Outcome);
            Assert.AreEqual(Status.InvalidData, Evaluate(Feature.Pallets, input, 1, 1).Outcome);
            Assert.AreEqual(Status.InvalidData, Evaluate(Feature.Pallets, input, 2, 1).Outcome);
            Assert.AreEqual(Status.InvalidData, Evaluate(Feature.Pallets, new Batch[0], 1, 2).Outcome);
        }

        [Test]
        public void InvalidSecondBatchDiscardsPartialResults()
        {
            var first = new Batch("A", 1, 1, 0);
            var invalid = new[]
            {
                new Batch(null, 1, 1, 0), new Batch("", 1, 1, 0), new Batch(" ", 1, 1, 0),
                new Batch("A", 2, 1, 1), new Batch("B", 0, 1, 0), new Batch("B", -1, 1, 0),
                new Batch("B", 1, 0, 0), new Batch("B", 1, -1, 0), new Batch("B", 1, 1, -1),
                new Batch("B", 1, 1, 2), new Batch("B", long.MaxValue, 1, 1)
            };
            foreach (var batch in invalid)
            {
                var result = Evaluate(Feature.Pallets, new[] { first, batch }, 1, 2);
                Assert.AreEqual(Status.InvalidData, result.Outcome);
                Assert.IsNull(result.Accepted);
                Assert.IsNull(result.Recheck);
                Assert.IsNull(result.Rejected);
            }
        }
    }
}
