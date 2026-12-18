using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ParquetShade;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample identifiers and pack counts.
    public class B4902Tests
    {
        [Test]
        public void SmallestSufficientFreeStockWinsWithoutMutatingInput()
        {
            var batches = new[] {
                new Batch("A", "oak", 13, 0, 0),
                new Batch("B", "oak", 20, 6, 3),
                new Batch("C", "Oak", 10, 0, 0),
                new Batch("D", "oak", 10, 0, 1)
            };
            var snapshot = (Batch[])batches.Clone();
            const Feature trailer = Feature.Pallets | Feature.Refrigeration;
            var result = Select(trailer, "oak", 10, batches);
            Assert.AreEqual(Status.Ready, result.Status);
            Assert.AreEqual("B", result.Plan.Value.BatchId);
            Assert.AreEqual(10, result.Plan.Value.Packs);
            Assert.AreEqual(1, result.Plan.Value.Remaining);
            Assert.AreEqual(0, result.Shortfall);
            Assert.AreEqual(result, Select(trailer, "oak", 10, batches));
            CollectionAssert.AreEqual(snapshot, batches);
        }

        [TestCase(10, Status.Ready, 0)]
        [TestCase(11, Status.Shortage, 1)]
        public void OrdinalTieAndNoPooling(int packs, Status expected, int missing)
        {
            var batches = new[] {
                new Batch("a", "P", 10, 0, 0),
                new Batch("Z", "P", 15, 2, 3),
                new Batch("A", "P", 9, 0, 0)
            };
            var result = Select(Feature.Pallets, "P", packs, batches);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual("Z", result.BestBatchId);
            Assert.AreEqual(missing, result.Shortfall);
            Assert.AreEqual(missing == 0, result.Plan.HasValue);
            if (missing == 0) Assert.AreEqual(0, result.Plan.Value.Remaining);
            System.Array.Reverse(batches);
            Assert.AreEqual(result, Select(Feature.Pallets, "P", packs, batches));
        }

        [Test]
        public void AbsentOrFullyHeldStock()
        {
            var empty = Select(Feature.Pallets, "P", long.MaxValue, new Batch[0]);
            Assert.AreEqual(Status.Shortage, empty.Status);
            Assert.IsNull(empty.BestBatchId);
            Assert.AreEqual(long.MaxValue, empty.Shortfall);
            var held = Select(Feature.Pallets, "P", 1, new[] {
                new Batch("X", "Q", long.MaxValue, 0, 0),
                new Batch("Y", "P", long.MaxValue, long.MaxValue - 1, 1)
            });
            Assert.AreEqual(Status.Shortage, held.Status);
            Assert.AreEqual("Y", held.BestBatchId);
            Assert.AreEqual(1, held.Shortfall);
            Assert.IsNull(held.Plan);
        }

        [Test]
        public void LargestStockIsValid()
        {
            var result = Select(Feature.Pallets, "P", 1,
                new[] { new Batch("X", "P", long.MaxValue, 0, 0) });
            Assert.AreEqual(long.MaxValue - 1, result.Plan.Value.Remaining);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase((Feature)9, Status.Unknown)]
        [TestCase(Feature.None, Status.Incompatible)]
        [TestCase(Feature.LooseBulk, Status.Incompatible)]
        public void TrailerCheckedFirst(Feature? declared, Status expected)
        {
            var result = Select(declared, null, 0, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Plan);
            Assert.IsNull(result.BestBatchId);
        }

        [TestCase(null, "P", 1, 0, 0)]
        [TestCase("X", " ", 1, 0, 0)]
        [TestCase("A", "Q", 1, 0, 0)]
        [TestCase("X", "P", -1, 0, 0)]
        [TestCase("X", "P", 1, -1, 0)]
        [TestCase("X", "P", 1, 0, -1)]
        [TestCase("X", "P", 1, 2, 0)]
        [TestCase("X", "P", long.MaxValue, long.MaxValue, 1)]
        public void InvalidEvenAfterExactMatch(string id, string pattern, long stock, long reserved, long blocked)
        {
            var result = Select(Feature.Pallets, "P", 1, new[] {
                new Batch("A", "P", 1, 0, 0),
                new Batch(id, pattern, stock, reserved, blocked)
            });
            Assert.AreEqual(Status.InvalidData, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void InvalidOrder()
        {
            var rows = new Batch[0];
            Assert.AreEqual(Status.InvalidData, Select(Feature.Pallets, " ", 1, rows).Status);
            Assert.AreEqual(Status.InvalidData, Select(Feature.Pallets, "P", 0, rows).Status);
            Assert.AreEqual(Status.InvalidData, Select(Feature.Pallets, "P", long.MinValue, rows).Status);
            Assert.AreEqual(Status.InvalidData, Select(Feature.Pallets, "P", 1, null).Status);
        }
    }
}
