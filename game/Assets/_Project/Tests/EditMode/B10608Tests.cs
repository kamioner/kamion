using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.SquashPanelLiftBatches;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional lift capacities and pallet loads.
    public class B10608Tests
    {
        [Test]
        public void BothLimitsPreserveQueueAndRepeatExactly()
        {
            var queue = new[] {
                new Pallet("Z", 60000), new Pallet("a", 40000),
                new Pallet("A", 20000, 2), new Pallet("D", 10000), new Pallet("B", 5000)
            };
            var original = (Pallet[])queue.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Plan(Pallets | Refrigeration, queue, 100000, 3);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
                Assert.IsNull(result.FirstImpossibleId);
                Assert.AreEqual(3, result.Batches.Count);
                CheckBatch(result.Batches[0], 100000, 2, "Z", "a");
                CheckBatch(result.Batches[1], 30000, 3, "A", "D");
                CheckBatch(result.Batches[2], 5000, 1, "B");
                CollectionAssert.AreEqual(original, queue);
            }
        }

        static void CheckBatch(Batch batch, long mass, int places, params string[] ids)
        {
            CollectionAssert.AreEqual(ids, batch.PalletIds);
            Assert.AreEqual(mass, batch.MassG);
            Assert.AreEqual(places, batch.Places);
        }

        [Test]
        public void SingleOverweightPalletCannotEnterEmptyLift()
        {
            var result = Plan(Pallets, new[] { new Pallet("P", 101) }, 100, 1);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual("P", result.FirstImpossibleId);
            Assert.AreEqual(0, result.Batches.Count);
        }

        [Test]
        public void StopsAtFirstObstructionWithoutSkipping()
        {
            var queue = new[] { new Pallet("D", 2), new Pallet("Z", 1, 3),
                new Pallet("B", 1), new Pallet("A", 11) };
            var result = Plan(Pallets, queue, 10, 2);
            Assert.AreEqual("Z", result.FirstImpossibleId);
            Assert.AreEqual(1, result.Batches.Count);
            CheckBatch(result.Batches[0], 2, 1, "D");
        }

        [Test]
        public void SumsCannotWrap()
        {
            var queue = new[] { new Pallet("X", long.MaxValue),
                new Pallet("Y", 1, int.MaxValue), new Pallet("Z", 1) };
            var result = Plan(Pallets, queue, long.MaxValue, int.MaxValue);
            Assert.AreEqual(3, result.Batches.Count);
            CheckBatch(result.Batches[0], long.MaxValue, 1, "X");
            CheckBatch(result.Batches[1], 1, int.MaxValue, "Y");
            CheckBatch(result.Batches[2], 1, 1, "Z");
        }

        [Test]
        public void EmptyQueueCompletes()
        {
            var result = Plan(Pallets, Array.Empty<Pallet>(), 1, 1);
            Assert.AreEqual(0, result.Batches.Count);
            Assert.IsNull(result.FirstImpossibleId);
        }

        [Test]
        public void InvalidDataIncludesTailBeyondObstruction()
        {
            var queue = new[] { new Pallet("P", 2) };
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, null, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, queue, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, queue, 1, -1));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { queue[0], queue[0] }, 1, 1));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { new Pallet(" ", 1) }, 1, 1));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { default(Pallet) }, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, new[] { new Pallet("P", 0) }, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, new[] { new Pallet("P", 1, -1) }, 1, 1));
        }

        [Test]
        public void MissingDeclarationBlocksBeforeValidation()
        {
            var result = Plan(null, null, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Verdict);
            Assert.IsNull(result.Batches);
            Assert.IsNull(result.FirstImpossibleId);
        }

        [Test]
        public void MissingPalletFeatureBlocksBeforeValidation()
        {
            var result = Plan(None, null, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Verdict);
            Assert.IsNull(result.Batches);
            Assert.IsNull(result.FirstImpossibleId);
        }
    }
}
