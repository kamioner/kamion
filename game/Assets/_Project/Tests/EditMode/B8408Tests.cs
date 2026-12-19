using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MicrofilmSensorGap;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional trip and contract parameters.
    public sealed class B8408Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void IncludesBothEndsAndRepeatsWithoutReorderingInput()
        {
            var input = new[] { new Reading("z", 1460), new Reading("a", 1442),
                new Reading("A", 1442), new Reading("b", 1452) };
            var original = (Reading[])input.Clone();
            for (int run = 0; run < 2; run++)
            {
                var (status, report) = Analyze(Pallets, 1430, 1473, 10, input);
                Assert.AreEqual(CargoFit.Verdict.Compatible, status);
                Assert.AreEqual(2, report.Gaps.Count);
                Assert.AreEqual((1430L, 1442L, 2L), Values(report.Gaps[0]));
                Assert.AreEqual((1460L, 1473L, 3L), Values(report.Gaps[1]));
                Assert.AreEqual(5L, report.TotalExcessMinutes);
                CollectionAssert.AreEqual(original, input);
            }
        }

        private static (long, long, long) Values(Gap gap) =>
            (gap.FromMinute, gap.ToMinute, gap.ExcessMinutes);

        [TestCase(9, 0)]
        [TestCase(10, 0)]
        [TestCase(11, 1)]
        [TestCase(long.MaxValue, long.MaxValue - 10)]
        public void EmptyTripLog(long receipt, long excess)
        {
            var report = Analyze(Pallets, 0, receipt, 10, Array.Empty<Reading>()).Result;
            Assert.AreEqual(excess, report.TotalExcessMinutes);
            Assert.AreEqual(excess > 0 ? 1 : 0, report.Gaps.Count);
            if (excess > 0) Assert.AreEqual((0L, receipt, excess), Values(report.Gaps[0]));
        }

        [Test]
        public void InternalGapNearMaximumMinute()
        {
            const long end = long.MaxValue;
            var report = Analyze(Pallets, end - 12, end, 10,
                new[] { new Reading("a", end - 12), new Reading("b", end - 1) }).Result;
            Assert.AreEqual(1, report.Gaps.Count);
            Assert.AreEqual((end - 12, end - 1, 1L), Values(report.Gaps[0]));
            Assert.AreEqual(1L, report.TotalExcessMinutes);
        }

        [TestCase(-1, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        public void GatePrecedesValidation(int mask, CargoFit.Verdict expected)
        {
            CargoFit.Feature? declared = mask < 0 ? (CargoFit.Feature?)null : (CargoFit.Feature)mask;
            var result = Analyze(declared, -1, 0, 0, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var empty = Array.Empty<Reading>();
            Assert.Throws<ArgumentNullException>(() => Analyze(Pallets, 1, 3, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Analyze(Pallets, -1, 3, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Analyze(Pallets, 3, 3, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Analyze(Pallets, 4, 3, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Analyze(Pallets, 1, 3, 0, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Analyze(Pallets, 1, 3, -1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Analyze(Pallets, 1, 3, 1, new[] { new Reading("a", 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Analyze(Pallets, 1, 3, 1, new[] { new Reading("a", 3) }));
            Assert.Throws<ArgumentException>(() => Analyze(Pallets, 1, 3, 1, new[] { new Reading(" ", 1) }));
            Assert.Throws<ArgumentException>(() => Analyze(Pallets, 1, 3, 1,
                new[] { new Reading("a", 1), new Reading("a", 2) }));
        }
    }
}
