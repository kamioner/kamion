using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic projection and site dimensions.
    public class B6502Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(2001, 1250, 1750, 0L, 4000L, 2502L, 3501L)]
        [TestCase(2000, 1250, 1750, 2600L, 3200L, 2600L, 3200L)]
        [TestCase(2000, 1250, 1750, 3500L, 4000L, 3500L, 3500L)]
        [TestCase(2000, 1250, 1750, 0L, 2500L, 2500L, 2500L)]
        [TestCase(2000, 1500, 1500, 3000L, 3000L, 3000L, 3000L)]
        [TestCase(int.MaxValue, 1000, int.MaxValue, 0L, long.MaxValue, 2147483647L, 4611686014132420L)]
        public void InclusiveRange(int width, int low, int high, long start, long end, long min, long max)
        {
            var result = CinemaThrow.Calculate(Pallets, width, low, high, start, end);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(min, result.Range?.MinMm);
            Assert.AreEqual(max, result.Range?.MaxMm);
        }

        [TestCase(2001, 1250, 1250, 0, 4000)]
        [TestCase(500, 1001, 1001, 500, 501)]
        [TestCase(2000, 1250, 1750, 3501, 4000)]
        [TestCase(2000, 1250, 1750, 0, 2499)]
        public void NoWholePosition(int width, int low, int high, int start, int end)
        {
            var result = CinemaThrow.Calculate(Pallets, width, low, high, start, end);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsNull(result.Range);
        }

        [TestCase(0, 1000, 1500, 0, 1000)]
        [TestCase(-1, 1000, 1500, 0, 1000)]
        [TestCase(1000, 0, 1500, 0, 1000)]
        [TestCase(1000, 1501, 1500, 0, 1000)]
        [TestCase(1000, 1000, 1500, -1, 1000)]
        [TestCase(1000, 1000, 1500, 1001, 1000)]
        public void RejectsInvalidGeometry(int width, int low, int high, int start, int end)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CinemaThrow.Calculate(Pallets, width, low, high, start, end));
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)9, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible)]
        public void BlocksOperation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = CinemaThrow.Calculate(declared, 2000, 1250, 1750, 0, 4000);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Range);
        }

        [Test]
        public void RepeatedCallsWithExtraFeaturesAgree()
        {
            const CargoFit.Feature features = Pallets | CargoFit.Feature.LooseBulk;
            var first = CinemaThrow.Calculate(features, 2001, 1250, 1750, 0, 4000);
            Assert.IsTrue(first.Range.HasValue);
            Assert.AreEqual(first, CinemaThrow.Calculate(features, 2001, 1250, 1750, 0, 4000));
        }
    }
}
