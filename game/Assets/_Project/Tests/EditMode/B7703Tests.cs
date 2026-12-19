using System;
using Game.Gameplay;
using NUnit.Framework;
using Batch = Game.Gameplay.CulletMagnet.Batch;
using static Game.Gameplay.CulletMagnet;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses and capacities in grams.
    public class B7703Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void ExhaustsMidBatchAndBalancesTrip()
        {
            var batches = new[] { new Batch("Z", 100, 8), new Batch("A", 60, 10), new Batch("a", 40, 2) };
            var run = Simulate(Bulk | CargoFit.Feature.Pallets, batches, 13);
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            var trip = run.Trip;
            Assert.AreEqual(3, trip.Cleaned.Count);
            Assert.AreEqual(new Batch("Z", 92, 0), trip.Cleaned[0]);
            Assert.AreEqual(new Batch("A", 55, 5), trip.Cleaned[1]);
            Assert.AreEqual(new Batch("a", 40, 2), trip.Cleaned[2]);
            Assert.AreEqual(200L, trip.InputG);
            Assert.AreEqual(187L, trip.OutputG);
            Assert.AreEqual(13L, trip.RecoveredG);
            Assert.AreEqual(7L, trip.RemainingMetalG);
            Assert.AreEqual(0L, trip.UnusedCapacityG);
            Assert.AreEqual(trip.InputG, trip.OutputG + trip.RecoveredG);
            Assert.AreEqual(20L, trip.RemainingMetalG + trip.RecoveredG);
        }

        [Test]
        public void RepeatsWithoutChangingSource()
        {
            var source = new[] { new Batch("B", 9, 4) };
            var first = Simulate(Bulk, source, 3).Trip;
            Assert.AreEqual(new Batch("B", 9, 4), source[0]);
            var second = Simulate(Bulk, source, 3).Trip;
            source[0] = default;
            Assert.AreEqual(new Batch("B", 6, 1), first.Cleaned[0]);
            Assert.AreEqual(first.Cleaned[0], second.Cleaned[0]);
            Assert.AreEqual(first.RecoveredG, second.RecoveredG);
        }

        [Test]
        public void ZeroExactAndSpareCapacity()
        {
            var source = new[] { new Batch("X", 5, 5), new Batch("Y", 3, 0), new Batch("Z", 2, 1) };
            Assert.AreEqual(6L, Simulate(Bulk, source, 0).Trip.RemainingMetalG);
            var exact = Simulate(Bulk, source, 5).Trip;
            Assert.AreEqual(new Batch("X", 0, 0), exact.Cleaned[0]);
            Assert.AreEqual(source[1], exact.Cleaned[1]);
            Assert.AreEqual(source[2], exact.Cleaned[2]);
            var spare = Simulate(Bulk, source, 9).Trip;
            Assert.AreEqual(3L, spare.UnusedCapacityG);
            Assert.AreEqual(0L, spare.RemainingMetalG);
            Assert.AreEqual(4L, spare.OutputG);
            Assert.AreEqual(9L, Simulate(Bulk, Array.Empty<Batch>(), 9).Trip.UnusedCapacityG);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Simulate(null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Trip);
            var flags = Simulate((CargoFit.Feature)128 | Bulk, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, flags.Status);
            Assert.IsNull(flags.Trip);
            var rejected = Simulate(CargoFit.Feature.None, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Trip);
        }

        [Test]
        public void RejectsInvalidInputEvenAfterExhaustion()
        {
            var valid = new Batch("B", 1, 1);
            Assert.Throws<ArgumentNullException>(() => Simulate(Bulk, null, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Simulate(Bulk, new[] { valid }, -1));
            Assert.Throws<ArgumentException>(() => Simulate(Bulk, new[] { valid, valid }, 1));
            Assert.Throws<ArgumentException>(() => Simulate(Bulk, new[] { new Batch(null, 1, 0) }, 1));
            Assert.Throws<ArgumentException>(() => Simulate(Bulk, new[] { new Batch(" ", 1, 0) }, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Simulate(Bulk, new[] { new Batch("A", 0, 0) }, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Simulate(Bulk, new[] { new Batch("A", 1, -1) }, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Simulate(Bulk, new[] { valid, new Batch("A", 1, 2) }, 1));
        }

        [Test]
        public void ChecksGrossMassEvenWhenOutputFits()
        {
            var max = new Batch("A", long.MaxValue, long.MaxValue);
            Assert.AreEqual(long.MaxValue, Simulate(Bulk, new[] { max }, long.MaxValue).Trip.RecoveredG);
            Assert.Throws<OverflowException>(() => Simulate(Bulk, new[] { max, new Batch("B", 1, 0) }, long.MaxValue));
        }
    }
}
