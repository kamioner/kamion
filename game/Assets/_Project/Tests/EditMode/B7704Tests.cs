using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CulletCeramic;

namespace Game.Tests.EditMode
{
    // All example data are WORKING_VALUE.
    public class B7704Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void UnequalSamplesAreWeightedAndRepeatable()
        {
            var samples = new[] { new Sample("D", "a", 100, 1), new Sample("D", "A", 9900, 1) };
            var first = Evaluate(Bulk, "D", samples, 200);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            Assert.AreEqual(Decision.Accepted, first.Measurement.Value.Status);
            Assert.AreEqual(10000L, first.Measurement.Value.MassG);
            Assert.AreEqual(2L, first.Measurement.Value.CeramicG);
            Assert.AreEqual(first, Evaluate(Bulk, "D", samples, 200));
            Assert.AreEqual(new Sample("D", "a", 100, 1), samples[0]);
            Assert.AreEqual(new Sample("D", "A", 9900, 1), samples[1]);
            Assert.AreEqual(Decision.Rejected, Evaluate(Bulk, "D", samples, 199).Measurement.Value.Status);
        }

        [TestCase(3000000L, 4L, 1, Decision.Rejected)]
        [TestCase(3000000L, 2L, 1, Decision.Accepted)]
        [TestCase(1L, 0L, 0, Decision.Accepted)]
        [TestCase(long.MaxValue, long.MaxValue, 1000000, Decision.Accepted)]
        [TestCase(long.MaxValue, 4611686018427387904L, 500000, Decision.Rejected)]
        public void ExactLimitComparison(long mass, long ceramic, int limit, Decision expected)
        {
            var result = Evaluate(Bulk, "D", new[] { new Sample("D", "S", mass, ceramic) }, limit);
            Assert.AreEqual(expected, result.Measurement.Value.Status);
        }

        [Test]
        public void EmptyIsUnmeasured()
        {
            var result = Evaluate(Bulk, "D", Array.Empty<Sample>(), 0);
            Assert.AreEqual(Decision.NoMeasurement, result.Measurement.Value.Status);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.Pallets, CargoFit.Verdict.Incompatible)]
        public void FitPrecedesValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Evaluate(declared, null, null, -1);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsFalse(result.Measurement.HasValue);
        }

        [Test]
        public void InvalidInputAndOverflow()
        {
            var s = new Sample("D", "S", 1, 1);
            Assert.Throws<ArgumentNullException>(() => Evaluate(Bulk, "D", null, 0));
            Assert.Throws<ArgumentException>(() => Evaluate(Bulk, " ", new[] { s }, 0));
            Assert.Throws<ArgumentException>(() => Evaluate(Bulk, "D", new[] { s, s }, 0));
            Assert.Throws<ArgumentException>(() => Evaluate(Bulk, "D", new[] { new Sample("D", " ", 1, 0) }, 0));
            Assert.Throws<ArgumentException>(() => Evaluate(Bulk, "D", new[] { s, new Sample("d", "T", 1, 0) }, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Bulk, "D", new[] { s }, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Bulk, "D", new[] { s }, 1000001));
            Assert.Throws<OverflowException>(() => Evaluate(Bulk, "D", new[] { s, new Sample("D", "T", long.MaxValue, 0) }, 0));
        }

        [TestCase(0, 0)]
        [TestCase(-1, 0)]
        [TestCase(1, -1)]
        [TestCase(1, 2)]
        public void InvalidMass(int mass, int ceramic)
        {
            var samples = new[] { new Sample("D", "S", mass, ceramic) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Bulk, "D", samples, 0));
        }
    }
}
