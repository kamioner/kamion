using System;
using Game.Gameplay;
using NUnit.Framework;
using Run = Game.Gameplay.DomePower.Run;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic schedules, minutes and watts.
    public class B6609Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void FirstOverloadSurvivesChangesAndLaterPeak()
        {
            var runs = new[]
            {
                new Run("laser", 1450, 1455, 200),
                new Run("fan", 1430, 1460, 100),
                new Run("sound", 1439, 1441, 10),
                new Run("lamp", 1438, 1440, 30),
                new Run("spare", 1440, 1443, 40)
            };
            var original = (Run[])runs.Clone();
            var result = DomePower.Check(Pallets | CargoFit.Feature.Refrigeration, 100, runs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(300L, result.Power.Value.PeakWatts);
            Assert.AreEqual((1438L, 1443L), result.Power.Value.FirstOverload);
            Assert.IsFalse(result.Power.Value.WithinLimit);
            Assert.AreEqual(result, DomePower.Check(Pallets, 100, runs));
            CollectionAssert.AreEqual(original, runs);
            Array.Reverse(runs);
            Assert.AreEqual(result, DomePower.Check(Pallets, 100, runs));
        }

        [TestCase(100, true)]
        [TestCase(99, false)]
        public void SimultaneousSwapAtLimit(int limit, bool fits)
        {
            var power = DomePower.Check(Pallets, limit, new[]
            {
                new Run("a", 5, 10, 100), new Run("z", 0, 5, 100)
            }).Power.Value;
            Assert.AreEqual(100L, power.PeakWatts);
            Assert.AreEqual(fits, power.WithinLimit);
            if (fits) Assert.IsNull(power.FirstOverload);
            else Assert.AreEqual((0L, 10L), power.FirstOverload);
        }

        [Test]
        public void EmptySchedule()
        {
            var power = DomePower.Check(Pallets, 0, Array.Empty<Run>()).Power.Value;
            Assert.AreEqual(0L, power.PeakWatts);
            Assert.IsNull(power.FirstOverload);
        }

        [Test]
        public void MaximumValuesAtBoundary()
        {
            var power = DomePower.Check(Pallets, 0, new[]
            {
                new Run("A", 0, 1, long.MaxValue), new Run("a", 1, long.MaxValue, long.MaxValue)
            }).Power.Value;
            Assert.AreEqual(long.MaxValue, power.PeakWatts);
            Assert.AreEqual((0L, long.MaxValue), power.FirstOverload);
        }

        [Test]
        public void RealOverflowIsRejected()
        {
            Assert.Throws<OverflowException>(() => DomePower.Check(Pallets, 1, new[]
            {
                new Run("a", 0, 2, long.MaxValue), new Run("b", 1, 3, 1)
            }));
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible)]
        public void CargoStopsCalculation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = DomePower.Check(declared, -1, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Power);
        }

        [TestCase(-1, 2, 1)]
        [TestCase(2, 2, 1)]
        [TestCase(2, 1, 1)]
        [TestCase(0, 1, 0)]
        [TestCase(0, 1, -1)]
        public void InvalidRun(int from, int to, int watts)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                DomePower.Check(Pallets, 1, new[] { new Run("fan", from, to, watts) }));
        }

        [TestCase(null)]
        [TestCase(" ")]
        [TestCase(" fan")]
        [TestCase("fan")]
        public void InvalidOrDuplicateId(string id)
        {
            Assert.Throws<ArgumentException>(() => DomePower.Check(Pallets, 1, new[]
            {
                new Run("fan", 0, 1, 1), new Run(id, 1, 2, 1)
            }));
        }

        [Test]
        public void InvalidSchedule()
        {
            Assert.Throws<ArgumentNullException>(() => DomePower.Check(Pallets, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => DomePower.Check(Pallets, -1, Array.Empty<Run>()));
        }
    }
}
