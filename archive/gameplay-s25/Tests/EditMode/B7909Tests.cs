using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PaneRescueShock;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample readings, times and limits are synthetic.
    public class B7909Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GapAtLimitChainsAndMaximumCanBeInternal()
        {
            var samples = new[] { new Sample("z", 0, 6), new Sample("A", 2, 9), new Sample("a", 4, 7) };
            var result = Analyze(Pallets | CargoFit.Feature.Refrigeration, samples, 5, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(1, result.Episodes.Count);
            Assert.AreEqual(new Sample("z", 0, 6), result.Episodes[0].First);
            Assert.AreEqual(new Sample("a", 4, 7), result.Episodes[0].Last);
            Assert.AreEqual(9, result.Episodes[0].Maximum);
        }

        [Test]
        public void GapAboveLimitStartsFinalSingleton()
        {
            var log = Analyze(Pallets, new[] { new Sample("b", 1, 9), new Sample("a", 4, 6) }, 5, 2).Episodes;
            Assert.AreEqual(2, log.Count);
            Assert.AreEqual("b", log[0].Last.Id);
            Assert.AreEqual("a", log[1].First.Id);
            Assert.AreEqual(log[1].First, log[1].Last);
            Assert.AreEqual(6, log[1].Maximum);
        }

        [Test]
        public void NormalReadingsSplitAndClose()
        {
            var log = Analyze(Pallets, new[] { new Sample("a", 1, 8), new Sample("b", 2, 5),
                new Sample("c", 3, 7), new Sample("d", 4, 0) }, 5, 3).Episodes;
            Assert.AreEqual(2, log.Count);
            Assert.AreEqual("a", log[0].Last.Id);
            Assert.AreEqual("c", log[1].Last.Id);
        }

        [Test]
        public void NoExceedanceIsValid()
        {
            Assert.AreEqual(0, Analyze(Pallets, Array.Empty<Sample>(), 0, 0).Episodes.Count);
            Assert.AreEqual(0, Analyze(Pallets, new[] { new Sample("x", 0, 0) }, 0, 0).Episodes.Count);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Analyze(null, null, -1, -1);
            var invalidFlag = Analyze((CargoFit.Feature)8, null, -1, -1);
            var missing = Analyze(CargoFit.Feature.None, null, -1, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Episodes);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalidFlag.Verdict);
            Assert.IsNull(invalidFlag.Episodes);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Verdict);
            Assert.IsNull(missing.Episodes);
        }

        [Test]
        public void RejectsInvalidInputAndLimits()
        {
            Assert.Throws<ArgumentNullException>(() => Analyze(Pallets, null, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Analyze(Pallets, Array.Empty<Sample>(), -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Analyze(Pallets, Array.Empty<Sample>(), 0, -1));
            Assert.Throws<ArgumentException>(() => Analyze(Pallets, new[] { new Sample("x", -1, 1) }, 0, 0));
            Assert.Throws<ArgumentException>(() => Analyze(Pallets, new[] { new Sample("x", 0, -1) }, 0, 0));
            Assert.Throws<ArgumentException>(() => Analyze(Pallets, new[] { default(Sample) }, 0, 0));
            Assert.Throws<ArgumentException>(() => Analyze(Pallets, new[] { new Sample(" ", 0, 1) }, 0, 0));
        }

        [Test]
        public void RejectsDuplicatesAndDisorderedTimes()
        {
            var first = new Sample("x", 2, 8);
            Assert.Throws<ArgumentException>(() => Analyze(Pallets, new[] { first, new Sample("x", 3, 0) }, 5, 2));
            Assert.Throws<ArgumentException>(() => Analyze(Pallets, new[] { first, new Sample("y", 2, 7) }, 5, 2));
            Assert.Throws<ArgumentException>(() => Analyze(Pallets, new[] { first, new Sample("y", 1, 7) }, 5, 2));
        }

        [Test]
        public void ExtremeTimesRepeatWithoutMutation()
        {
            var samples = new[] { new Sample("z", long.MaxValue - 1, 1), new Sample("a", long.MaxValue, int.MaxValue) };
            var snapshot = (Sample[])samples.Clone();
            var first = Analyze(Pallets, samples, 0, long.MaxValue).Episodes;
            var second = Analyze(Pallets, samples, 0, long.MaxValue).Episodes;
            Assert.AreEqual(1, first.Count);
            Assert.AreEqual(int.MaxValue, first[0].Maximum);
            Assert.AreEqual(1, second.Count);
            Assert.AreEqual(first[0], second[0]);
            Assert.AreEqual(snapshot[0], samples[0]);
            Assert.AreEqual(snapshot[1], samples[1]);
            Assert.AreEqual(2, Analyze(Pallets, samples, 0, 0).Episodes.Count);
        }
    }
}
