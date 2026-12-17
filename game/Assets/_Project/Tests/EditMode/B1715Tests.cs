using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ChillDailyMinutes;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    public class B1715Tests
    {
        // WORKING_VALUE: compressed simulation days of unequal length.
        [Test]
        public void ClipsWindowSplitsAcrossTwoMidnightsAndKeepsIdleDay()
        {
            long[] bounds = { 10, 70, 131, 190, 250, 310 };
            var runs = new[] { (300L, 330L), (68L, 134L), (1L, 11L), (180L, 190L) };
            var original = runs.Clone();
            var result = Calculate(Feature.Refrigeration, bounds, runs);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new long[] { 3, 61, 13, 0, 10 }, result.DailySeconds);
            Assert.AreEqual(87L, result.TotalSeconds);
            Assert.AreEqual(original, runs);
        }

        [Test]
        public void ChecksDeclarationBeforeReadingPeriods()
        {
            foreach (Feature? declaration in new Feature?[] { null, Feature.None })
            {
                var result = Calculate(declaration, null, null);
                Assert.AreEqual(declaration.HasValue ? Verdict.Incompatible : Verdict.Unknown, result.Status);
                Assert.IsEmpty(result.DailySeconds);
                Assert.IsNull(result.TotalSeconds);
            }
        }

        [Test]
        public void HandlesAdjacentRunsAtLongLimitAndEmptyInput()
        {
            long[] bounds = { 0, 1, long.MaxValue };
            var result = Calculate(Feature.Refrigeration, bounds, new[] { (0L, 1L), (1L, long.MaxValue) });
            CollectionAssert.AreEqual(new[] { 1L, long.MaxValue - 1 }, result.DailySeconds);
            Assert.AreEqual(long.MaxValue, result.TotalSeconds);
            var idle = Calculate(Feature.Refrigeration, bounds, Array.Empty<(long, long)>());
            CollectionAssert.AreEqual(new long[] { 0, 0 }, idle.DailySeconds);
            Assert.AreEqual(0L, idle.TotalSeconds);
        }

        [Test]
        public void RejectsInvalidWindowAndPeriodsEvenOutsideWindow()
        {
            const Feature cold = Feature.Refrigeration;
            long[] bounds = { 0, 10 };
            Assert.Throws<ArgumentNullException>(() => Calculate(cold, bounds, null));
            Assert.Throws<ArgumentException>(() => Calculate(cold, new long[] { 1, 1 }, Array.Empty<(long, long)>()));
            Assert.Throws<ArgumentException>(() => Calculate(cold, bounds, new[] { (11L, 14L), (12L, 15L) }));
            Assert.Throws<ArgumentException>(() => Calculate(cold, bounds, new[] { (2L, 2L) }));
            Assert.Throws<ArgumentException>(() => Calculate(cold, bounds, new[] { (long.MinValue, long.MaxValue) }));
        }
    }
}
