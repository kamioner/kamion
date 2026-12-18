using System;
using Game.Gameplay;
using NUnit.Framework;
using Batch = Game.Gameplay.StandPickupWait.Batch;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario times in simulation minutes.
    public class B5614Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void LoadsInOrderAndWaitsOnlyForUnfinishedWork()
        {
            var batches = new[] { new Batch("z", 5, 8), new Batch("A", 3, 2), new Batch("a", 12, 4) };
            var original = (Batch[])batches.Clone();
            // Ready 105/108/120, loading [105,113), [113,115), [120,124).
            for (int run = 0; run < 2; run++)
            {
                var trip = StandPickupWait.Calculate(Pallets | CargoFit.Feature.LooseBulk, 100, 90, 98, batches);
                Assert.AreEqual(CargoFit.Verdict.Compatible, trip.Status);
                Assert.AreEqual(12L, trip.Result.Value.WaitMinutes);
                Assert.AreEqual(124L, trip.Result.Value.DepartureMinute);
                CollectionAssert.AreEqual(original, batches);
            }
        }

        [Test]
        public void CrewArrivesLastAndBatchesTouchAcrossMidnight()
        {
            var trip = StandPickupWait.Calculate(Pallets, 1420, 1435, 1436,
                new[] { new Batch("B", 3, 4), new Batch("A", 4, 2) });
            Assert.AreEqual(2L, trip.Result.Value.WaitMinutes);
            Assert.AreEqual(1444L, trip.Result.Value.DepartureMinute);
        }

        [Test]
        public void LateTruckLoadsBackToBack()
        {
            var trip = StandPickupWait.Calculate(Pallets, 0, 0, 10,
                new[] { new Batch("A", 2, 4), new Batch("B", 3, 6) });
            Assert.AreEqual(0L, trip.Result.Value.WaitMinutes);
            Assert.AreEqual(20L, trip.Result.Value.DepartureMinute);
        }

        [Test]
        public void FitPrecedesScheduleValidation()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)9 })
            {
                var unknown = StandPickupWait.Calculate(declared, -1, 0, 0, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
                Assert.IsFalse(unknown.Result.HasValue);
            }
            var rejected = StandPickupWait.Calculate(CargoFit.Feature.None, 0, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsFalse(rejected.Result.HasValue);
        }

        [Test]
        public void RejectsMissingAndDuplicateBatches()
        {
            Assert.Throws<ArgumentNullException>(() => StandPickupWait.Calculate(Pallets, 0, 0, 0, null));
            Assert.Throws<ArgumentException>(() => StandPickupWait.Calculate(Pallets, 0, 0, 0, Array.Empty<Batch>()));
            foreach (string id in new[] { null, "", " ", "A" })
                Assert.Throws<ArgumentException>(() => StandPickupWait.Calculate(Pallets, 0, 0, 0,
                    new[] { new Batch("A", 1, 1), new Batch(id, 2, 3) }));
        }

        [Test]
        public void RejectsInvalidTimes()
        {
            var valid = new[] { new Batch("A", 1, 1) };
            Assert.Throws<ArgumentOutOfRangeException>(() => StandPickupWait.Calculate(Pallets, -1, 0, 0, valid));
            Assert.Throws<ArgumentOutOfRangeException>(() => StandPickupWait.Calculate(Pallets, 0, -1, 0, valid));
            Assert.Throws<ArgumentOutOfRangeException>(() => StandPickupWait.Calculate(Pallets, 0, 0, -1, valid));
            foreach (long duration in new long[] { -1, 0 })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => StandPickupWait.Calculate(Pallets, 0, 0, 0,
                    new[] { new Batch("A", duration, 1) }));
                Assert.Throws<ArgumentOutOfRangeException>(() => StandPickupWait.Calculate(Pallets, 0, 0, 0,
                    new[] { new Batch("A", 1, duration) }));
            }
        }

        [Test]
        public void AllowsLastMinuteAndChecksBothClocks()
        {
            var batches = new[] { new Batch("A", 1, 1) };
            var trip = StandPickupWait.Calculate(Pallets, 0, 0, long.MaxValue - 1, batches);
            Assert.AreEqual(long.MaxValue, trip.Result.Value.DepartureMinute);
            Assert.Throws<OverflowException>(() => StandPickupWait.Calculate(Pallets, long.MaxValue, 0, 0, batches));
            Assert.Throws<OverflowException>(() => StandPickupWait.Calculate(Pallets, 0, 0, long.MaxValue, batches));
        }
    }
}
