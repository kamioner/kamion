using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.GritWetBatch.Outcome;

namespace Game.Tests.EditMode
{
    public class B3503Tests
    {
        private const Feature Bulk = Feature.LooseBulk;

        // WORKING_VALUE
        [TestCase(1L, 1L, 2, Bulk, Outcome.Fits, 2, 0L)]
        [TestCase(1L, 1L, 1L, Bulk, Outcome.OverCapacity, 2, 1L)]
        [TestCase(900L, 100L, 1000L, Bulk, Outcome.Fits, 1000L, 0L)]
        [TestCase(901L, 100L, 990L, Bulk, Outcome.OverCapacity, 1002L, 12L)]
        [TestCase(1L, 999L, 0L, Bulk, Outcome.OverCapacity, 1000L, 1000L)]
        [TestCase(0L, 999L, 0L, Bulk, Outcome.Fits, 0L, 0L)]
        [TestCase(long.MaxValue, 0L, long.MaxValue, Bulk, Outcome.Fits, long.MaxValue, 0L)]
        [TestCase(long.MaxValue, 1L, 0L, Bulk, Outcome.Overflow, null, null)]
        [TestCase(-1L, 0L, 0L, Bulk, Outcome.InvalidInput, null, null)]
        [TestCase(1L, 0L, -1L, Bulk, Outcome.InvalidInput, null, null)]
        [TestCase(1L, -1L, 0L, Bulk, Outcome.InvalidInput, null, null)]
        [TestCase(1L, 1000L, 0L, Bulk, Outcome.InvalidInput, null, null)]
        [TestCase(1L, 1L, 2, null, Outcome.Unknown, null, null)]
        [TestCase(1L, 1L, 2, (Feature)8, Outcome.Unknown, null, null)]
        [TestCase(1L, 1L, 2, Feature.Pallets, Outcome.Incompatible, null, null)]
        [TestCase(-1L, 1000L, -1L, Feature.None, Outcome.Incompatible, null, null)]
        public void CalculatesMinimumAndExcess(long dry, int moisture, long payload,
            Feature? declared, Outcome expected, long? wet, long? excess)
        {
            var result = GritWetBatch.Calculate(dry, moisture, payload, declared);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(wet, result.WetKg);
            Assert.AreEqual(excess, result.ExcessKg);
        }
    }
}
