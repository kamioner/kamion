using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CulletMoisture;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic batch and contract data.
    public sealed class B7706Tests
    {
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void MixedBatchesAreRepeatableAndUnchanged()
        {
            var batches = new[] { new Batch("z", 2000, 125), new Batch("A", 500, 200) };
            var before = (Batch[])batches.Clone();
            var first = Calculate(Bulk | CargoFit.Feature.Pallets, batches, 2200);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(2150L, first.Result.Value.DryGrams);
            Assert.AreEqual(50L, first.Result.Value.ShortfallGrams);
            Assert.AreEqual(first, Calculate(Bulk | CargoFit.Feature.Pallets, batches, 2200));
            CollectionAssert.AreEqual(before, batches);
        }

        [Test]
        public void FractionsCarryOnceAndRemainderIsDiscarded()
        {
            var result = Calculate(Bulk, new[] { new Batch("a", 1, 100), new Batch("A", 1, 100) }, 2);
            Assert.AreEqual(1L, result.Result.Value.DryGrams);
            Assert.AreEqual(1L, result.Result.Value.ShortfallGrams);
        }

        [Test]
        public void ExactGramFromTwoHalves()
        {
            var result = Calculate(Bulk, new[] { new Batch("a", 1, 500), new Batch("b", 1, 500) }, 1);
            Assert.AreEqual(1L, result.Result.Value.DryGrams);
            Assert.AreEqual(0L, result.Result.Value.ShortfallGrams);
        }

        [Test]
        public void MoistureEndpointsAndSurplus()
        {
            var result = Calculate(Bulk, new[] {
                new Batch("dry", long.MaxValue, 0), new Batch("wet", long.MaxValue, 1000)
            }, 0);
            Assert.AreEqual(long.MaxValue, result.Result.Value.DryGrams);
            Assert.AreEqual(0L, result.Result.Value.ShortfallGrams);
        }

        [Test]
        public void EmptyDeliveryLeavesFullShortfall()
        {
            var result = Calculate(Bulk, Array.Empty<Batch>(), long.MaxValue);
            Assert.AreEqual(0L, result.Result.Value.DryGrams);
            Assert.AreEqual(long.MaxValue, result.Result.Value.ShortfallGrams);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Calculate(null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsFalse(unknown.Result.HasValue);
            var rejected = Calculate(CargoFit.Feature.None, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsFalse(rejected.Result.HasValue);
        }

        [Test]
        public void RejectsMissingOrRepeatedIds()
        {
            var batch = new Batch("x", 1, 0);
            Assert.Throws<ArgumentException>(() => Calculate(Bulk, new[] { batch, batch }, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Bulk, new[] { new Batch(" ", 1, 0) }, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Bulk, new[] { new Batch(null, 1, 0) }, 1));
        }

        [Test]
        public void RejectsInvalidQuantitiesAndMissingList()
        {
            Assert.Throws<ArgumentNullException>(() => Calculate(Bulk, null, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Bulk, Array.Empty<Batch>(), -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Bulk, new[] { new Batch("x", 0, 0) }, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Bulk, new[] { new Batch("x", -1, 0) }, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Bulk, new[] { new Batch("x", 1, -1) }, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Bulk, new[] { new Batch("x", 1, 1001) }, 1));
        }

        [Test]
        public void RejectsDryMassOverflow()
        {
            Assert.Throws<OverflowException>(() => Calculate(Bulk, new[] {
                new Batch("x", long.MaxValue, 0), new Batch("y", 1, 0)
            }, 1));
        }
    }
}
