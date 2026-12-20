using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuppetStageLift;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // Fictional scenario data (WORKING_VALUE).
    public class B11008Tests
    {
        [Test]
        public void MaximalBatchesRespectSlotsThenMassAndRepeatWithoutMutation()
        {
            var queue = new[] { new Pallet("Z", 200), new Pallet("A", 300),
                new Pallet("a", 400), new Pallet("C", 700), new Pallet("B", 300) };
            var original = (Pallet[])queue.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Plan(Feature.Pallets, queue, 1000, 2);
                Assert.AreEqual(Verdict.Compatible, result.Verdict);
                Assert.IsNull(result.FirstImpossibleId);
                Assert.AreEqual(3, result.Batches.Count);
                Assert.AreEqual(new[] { "Z", "A" }, result.Batches[0].PalletIds);
                Assert.AreEqual(500L, result.Batches[0].MassG);
                Assert.AreEqual(new[] { "a" }, result.Batches[1].PalletIds);
                Assert.AreEqual(400L, result.Batches[1].MassG);
                Assert.AreEqual(new[] { "C", "B" }, result.Batches[2].PalletIds);
                Assert.AreEqual(1000L, result.Batches[2].MassG);
                Assert.AreEqual(original, queue);
            }
        }

        [Test]
        public void SingleOverweightPalletCannotRideAlone()
        {
            var result = Plan(Feature.Pallets, new[] { new Pallet("Z", 1001) }, 1000, 2);
            Assert.AreEqual("Z", result.FirstImpossibleId);
            Assert.AreEqual(0, result.Batches.Count);
        }

        [Test]
        public void StopsAtFirstObstacleInQueueOrder()
        {
            var queue = new[] { new Pallet("B", 1), new Pallet("Z", 11), new Pallet("A", 12) };
            var result = Plan(Feature.Pallets, queue, 10, 2);
            Assert.AreEqual("Z", result.FirstImpossibleId);
            Assert.AreEqual(1, result.Batches.Count);
            Assert.AreEqual(new[] { "B" }, result.Batches[0].PalletIds);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Plan(null, null, 0, 0);
            Assert.AreEqual(Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Batches);
            Assert.IsNull(unknown.FirstImpossibleId);
            var rejected = Plan(Feature.None, null, 0, 0);
            Assert.AreEqual(Verdict.Incompatible, rejected.Verdict);
            Assert.IsNull(rejected.Batches);
            Assert.IsNull(rejected.FirstImpossibleId);
        }

        [Test]
        public void RejectsInvalidDataIncludingMalformedTail()
        {
            var p = new Pallet("X", 2);
            var queue = new[] { p };
            Assert.Throws<ArgumentNullException>(() => Plan(Feature.Pallets, null, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Feature.Pallets, queue, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Feature.Pallets, queue, 1, -1));
            Assert.Throws<ArgumentException>(() => Plan(Feature.Pallets, new[] { p, p }, 1, 1));
            Assert.Throws<ArgumentException>(() => Plan(Feature.Pallets, new[] { new Pallet(" ", 1) }, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Feature.Pallets, new[] { new Pallet("X", 0) }, 1, 1));
        }

        [Test]
        public void EmptyQueueNeedsNoTrips()
        {
            var result = Plan(Feature.Pallets, Array.Empty<Pallet>(), 1, 1);
            Assert.AreEqual(0, result.Batches.Count);
            Assert.IsNull(result.FirstImpossibleId);
        }

        [Test]
        public void SumBeyondLongMaxStartsNewBatch()
        {
            var queue = new[] { new Pallet("A", long.MaxValue), new Pallet("B", 1) };
            var result = Plan(Feature.Pallets, queue, long.MaxValue, int.MaxValue);
            Assert.AreEqual(2, result.Batches.Count);
            Assert.AreEqual(long.MaxValue, result.Batches[0].MassG);
            Assert.AreEqual(1L, result.Batches[1].MassG);
        }
    }
}
