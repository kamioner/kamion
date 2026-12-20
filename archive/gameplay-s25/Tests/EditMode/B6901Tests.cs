using System;
using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic harvests, capacities and stocks.
    public class B6901Tests
    {
        [TestCase(0L, 1000L, 0L, 0L, 0L, 0L)]
        [TestCase(1000L, 1000L, 1L, 1L, 0L, 1000L)]
        [TestCase(1001L, 1000L, 1L, 2L, 1L, 1L)]
        [TestCase(2350L, 1000L, 1L, 3L, 2L, 350L)]
        [TestCase(3000L, 1000L, 5L, 3L, 0L, 1000L)]
        [TestCase(long.MaxValue, 1L, 0L, long.MaxValue, long.MaxValue, 1L)]
        [TestCase(long.MaxValue, long.MaxValue, long.MaxValue, 1L, 0L, long.MaxValue)]
        public void PlansHarvest(long grams, long capacity, long stock, long required, long missing, long last)
        {
            var answer = FlaxOilBins.Calculate(grams, capacity, stock, Feature.Pallets | Feature.LooseBulk);
            Assert.That(answer.Status, Is.EqualTo(Verdict.Compatible));
            Assert.That(answer.Result.HasValue, Is.True);
            var plan = answer.Result.Value;
            Assert.That(plan.RequiredBins, Is.EqualTo(required));
            Assert.That(plan.MissingBins, Is.EqualTo(missing));
            Assert.That(plan.LastBinGrams, Is.EqualTo(last));
        }

        [TestCase(-1L, 1L, 0L, "harvestGrams")]
        [TestCase(0L, 0L, 0L, "capacityGrams")]
        [TestCase(1L, -1L, 0L, "capacityGrams")]
        [TestCase(1L, 1L, -1L, "availableBins")]
        public void RejectsInvalidData(long grams, long capacity, long stock, string parameter)
        {
            var error = Assert.Throws<ArgumentOutOfRangeException>(() =>
                FlaxOilBins.Calculate(grams, capacity, stock, Feature.Pallets));
            Assert.That(error.ParamName, Is.EqualTo(parameter));
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.Refrigeration, Verdict.Incompatible)]
        public void BlocksTrip(Feature? declared, Verdict expected)
        {
            var answer = FlaxOilBins.Calculate(1001, 1000, 1, declared);
            Assert.That(answer.Status, Is.EqualTo(expected));
            Assert.That(answer.Result, Is.Null);
        }

        [Test]
        public void RepeatedCallsReturnTheSamePlan()
        {
            var first = FlaxOilBins.Calculate(1001, 1000, 1, Feature.Pallets);
            FlaxOilBins.Calculate(0, 1, 0, null);
            Assert.That(FlaxOilBins.Calculate(1001, 1000, 1, Feature.Pallets), Is.EqualTo(first));
        }
    }
}
