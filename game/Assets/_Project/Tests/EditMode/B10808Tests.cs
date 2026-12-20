using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.IcefishSledLift;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tent pallets and sled capacities.
    public class B10808Tests
    {
        const CargoFit.Feature Fit = CargoFit.Feature.Pallets;

        [Test]
        public void MaximalBatchesRespectQueueMassAndSlots()
        {
            var queue = new[] { new Pallet("Z", 6), new Pallet("A", 5),
                new Pallet("a", 1), new Pallet("B", 2), new Pallet("C", 8) };
            var original = (Pallet[])queue.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Plan(Fit, queue, 10, 2);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.IsNull(result.FirstImpossibleId);
                Assert.AreEqual(3, result.Batches.Count);
                CollectionAssert.AreEqual(new[] { "Z" }, result.Batches[0].PalletIds);
                CollectionAssert.AreEqual(new[] { "A", "a" }, result.Batches[1].PalletIds);
                CollectionAssert.AreEqual(new[] { "B", "C" }, result.Batches[2].PalletIds);
                Assert.AreEqual(6L, result.Batches[0].MassG);
                Assert.AreEqual(6L, result.Batches[1].MassG);
                Assert.AreEqual(10L, result.Batches[2].MassG);
                CollectionAssert.AreEqual(original, queue);
            }
        }

        [Test]
        public void SingleOverweightPalletCannotStartBatch()
        {
            var result = Plan(Fit, new[] { new Pallet("P", 11) }, 10, 1);
            Assert.AreEqual("P", result.FirstImpossibleId);
            Assert.AreEqual(0, result.Batches.Count);
        }

        [Test]
        public void StopsAtFirstImpossibleInQueueOrder()
        {
            var result = Plan(Fit, new[] { new Pallet("B", 1), new Pallet("Z", 11),
                new Pallet("A", 12), new Pallet("C", 1) }, 10, 3);
            Assert.AreEqual("Z", result.FirstImpossibleId);
            Assert.AreEqual(1, result.Batches.Count);
            CollectionAssert.AreEqual(new[] { "B" }, result.Batches[0].PalletIds);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Plan(null, null, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Batches);
            Assert.IsNull(unknown.FirstImpossibleId);
            var rejected = Plan(CargoFit.Feature.None, null, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Fit);
            Assert.IsNull(rejected.Batches);
            Assert.IsNull(rejected.FirstImpossibleId);
        }

        [Test]
        public void RejectsInvalidDataEvenAfterImpossiblePallet()
        {
            var empty = Array.Empty<Pallet>();
            Assert.Throws<ArgumentNullException>(() => Plan(Fit, null, 10, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Fit, empty, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Fit, empty, 10, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Fit, new[] { new Pallet("P", 0) }, 10, 1));
            Assert.Throws<ArgumentException>(() => Plan(Fit, new[] { new Pallet(" ", 1) }, 10, 1));
            Assert.Throws<ArgumentException>(() => Plan(Fit, new[] { new Pallet("P", 11),
                new Pallet("P", 1) }, 10, 1));
        }

        [Test]
        public void EmptyQueueNeedsNoTrips()
        {
            var result = Plan(Fit, Array.Empty<Pallet>(), 10, 1);
            Assert.AreEqual(0, result.Batches.Count);
            Assert.IsNull(result.FirstImpossibleId);
        }

        [Test]
        public void SplitsBeforeLongOverflow()
        {
            var result = Plan(Fit, new[] { new Pallet("P", long.MaxValue),
                new Pallet("Q", 1) }, long.MaxValue, int.MaxValue);
            Assert.AreEqual(2, result.Batches.Count);
            Assert.AreEqual(long.MaxValue, result.Batches[0].MassG);
            Assert.AreEqual(1L, result.Batches[1].MassG);
        }
    }
}
