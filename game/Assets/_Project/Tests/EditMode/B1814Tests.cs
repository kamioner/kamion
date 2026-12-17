using NUnit.Framework;
using static Game.Gameplay.BulkDryReceipt;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // B-1814: all scenario inputs are WORKING_VALUE.
    public class B1814Tests
    {
        const Feature Bulk = Feature.LooseBulk;

        [TestCase(10000, 0)]
        [TestCase(9994, 1)]
        public void FloorsOnlyAfterSumming(int moisture, int grams)
        {
            var batches = new[] { new Batch(1, moisture), new Batch(1, moisture) };
            var result = Calculate(Bulk, batches, 2);
            Assert.AreEqual(Status.Accepted, result.Status);
            Assert.AreEqual(grams, result.DryGrams);
            Assert.AreEqual(grams - 2, result.DifferenceGrams);
        }

        [TestCase(10000)]
        [TestCase(9994)]
        [TestCase(10001)]
        public void ChecksDeclarationBeforeBatches(int moisture)
        {
            var batches = new[] { new Batch(1, moisture), new Batch(1, moisture) };
            Assert.AreEqual(Status.Unknown, Calculate(null, batches, 2).Status);
            Assert.AreEqual(Status.Incompatible, Calculate(Feature.None, batches, 2).Status);
        }

        [TestCase(1, 10001)]
        [TestCase(1, -1)]
        [TestCase(0, 0)]
        [TestCase(-1, 0)]
        public void InvalidBatchDiscardsPartialSum(int kg, int moisture)
        {
            var result = Calculate(Bulk, new[] { new Batch(1, 0), new Batch(kg, moisture) }, 2);
            Assert.AreEqual(Status.InvalidInput, result.Status);
            Assert.IsNull(result.DryGrams);
            Assert.IsNull(result.DifferenceGrams);
        }

        [Test]
        public void RejectsMissingBatchesAndNegativeTarget()
        {
            Assert.AreEqual(Status.InvalidInput, Calculate(Bulk, null, 0).Status);
            Assert.AreEqual(Status.InvalidInput, Calculate(Bulk, new Batch[0], 0).Status);
            Assert.AreEqual(Status.InvalidInput, Calculate(Bulk, new[] { new Batch(1, 0) }, -1).Status);
        }

        [Test]
        public void ChecksRangeOfWholeGrams()
        {
            var edge = new Batch(long.MaxValue, 9990);
            var result = Calculate(Bulk, new[] { edge, new Batch(1, 9991) }, 0);
            Assert.AreEqual(long.MaxValue, result.DryGrams);
            Assert.AreEqual(long.MaxValue, result.DifferenceGrams);
            Assert.AreEqual(Status.Overflow, Calculate(Bulk, new[] { edge, new Batch(1, 0) }, 0).Status);
            Assert.AreEqual(Status.Overflow, Calculate(Bulk, new[] { new Batch(long.MaxValue, 0) }, 0).Status);
        }

        [Test]
        public void ReportsSurplusWithoutChangingInput()
        {
            var batches = new[] { new Batch(1, 0), new Batch(1, 9991) };
            var original = (Batch[])batches.Clone();
            var result = Calculate(Bulk | Feature.Pallets, batches, 1);
            Assert.AreEqual(1000, result.DryGrams);
            Assert.AreEqual(999, result.DifferenceGrams);
            CollectionAssert.AreEqual(original, batches);
        }
    }
}
