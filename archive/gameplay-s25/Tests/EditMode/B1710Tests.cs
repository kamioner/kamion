using System;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.ChillDoorBudget;

namespace Game.Tests.EditMode
{
    public class B1710Tests
    {
        private const Feature Cold = Feature.Refrigeration;

        // WORKING_VALUE, simulation seconds.
        [TestCase(20, 25, 5, 30, 20, 5, 0)]
        [TestCase(20, 35, 10, 20, 25, 0, 0)]
        [TestCase(0, 50, 15, 20, 30, 0, 5)]
        [TestCase(0, 10, 40, 50, 0, 25, 0)]
        [TestCase(20, 35, 15, 25, 20, 5, 0)]
        [TestCase(12, 14, 30, 35, 7, 18, 0)]
        public void CountsUnionWithoutReorderingInput(long a, long b, long c, long d,
            long open, long remaining, long excess)
        {
            var periods = new[] { (a, b), (c, d) };
            var result = Calculate(Cold, 10, 40, 25, periods);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            var time = result.Time.Value;
            Assert.AreEqual(open, time.OpenSeconds);
            Assert.AreEqual(remaining, time.RemainingSeconds);
            Assert.AreEqual(excess, time.ExcessSeconds);
            CollectionAssert.AreEqual(new[] { (a, b), (c, d) }, periods);
        }

        [Test]
        public void ChecksDeclarationBeforeReadingTimes()
        {
            AssertBlocked(null, Verdict.Unknown);
            AssertBlocked(Feature.None, Verdict.Incompatible);
            AssertBlocked((Feature)8, Verdict.Unknown);
        }

        private static void AssertBlocked(Feature? declared, Verdict expected)
        {
            var result = Calculate(declared, -1, 0, -1, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Time.HasValue);
        }

        [Test]
        public void OverlapAtMaximumTimeDoesNotOverflow()
        {
            const long end = long.MaxValue;
            var result = Calculate(Cold | Feature.Pallets, 0, end, 0,
                new[] { (0L, end), (1L, end) });
            Assert.AreEqual(end, result.Time.Value.OpenSeconds);
            Assert.AreEqual(end, result.Time.Value.ExcessSeconds);
        }

        [Test]
        public void RejectsInvalidTimesEvenOutsideStop()
        {
            var empty = Array.Empty<(long, long)>();
            Assert.Throws<ArgumentNullException>(() => Calculate(Cold, 0, 1, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Cold, -1, 1, 0, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Cold, 2, 1, 0, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Cold, 0, 1, -1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Calculate(Cold, 0, 1, 0, new[] { (3L, 2L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Calculate(Cold, 0, 1, 0, new[] { (long.MinValue, long.MaxValue) }));
        }
    }
}
