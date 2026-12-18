using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.HoneyJarPlan;

namespace Game.Tests
{
    // B-4107. Sample stock, format and orders are WORKING_VALUE.
    public sealed class B4107Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(1250, 4, 5, 6, 2, 250, Limit.Honey)]
        [TestCase(3250, 2, 5, 6, 2, 2250, Limit.Jars)]
        [TestCase(3250, 4, 3, 6, 3, 1750, Limit.Lids)]
        [TestCase(3250, 4, 5, 1, 1, 2750, Limit.Order)]
        [TestCase(3250, 4, 4, 6, 4, 1250, Limit.Jars | Limit.Lids)]
        [TestCase(2000, 4, 4, 4, 4, 0, Limit.Honey | Limit.Jars | Limit.Lids | Limit.Order)]
        [TestCase(499, 4, 5, 6, 0, 499, Limit.Honey)]
        [TestCase(0, 0, 0, 6, 0, 0, Limit.Honey | Limit.Jars | Limit.Lids)]
        [TestCase(1250, 0, 0, 6, 0, 1250, Limit.Jars | Limit.Lids)]
        public void ReportsAllLimits(int grams, int jars, int lids, int order,
            int filled, int left, Limit limits)
        {
            var result = Calculate(Pallets | CargoFit.Feature.Refrigeration, "A", 500, grams, jars, lids, order);
            Assert.AreEqual(filled == 0 ? Outcome.NoFill : Outcome.Planned, result.Status);
            Assert.AreEqual(filled, result.Value.Value.Filled);
            Assert.AreEqual(left, result.Value.Value.RemainingGrams);
            Assert.AreEqual(limits, result.Value.Value.Limits);
        }

        [TestCase(null, 1, 1, 1, 1, 1)]
        [TestCase("", 1, 1, 1, 1, 1)]
        [TestCase(" ", 1, 1, 1, 1, 1)]
        [TestCase("A", 0, 1, 1, 1, 1)]
        [TestCase("A", -1, 1, 1, 1, 1)]
        [TestCase("A", 1, -1, 1, 1, 1)]
        [TestCase("A", 1, 1, -1, 1, 1)]
        [TestCase("A", 1, 1, 1, -1, 1)]
        [TestCase("A", 1, 1, 1, 1, 0)]
        [TestCase("A", 1, 1, 1, 1, -1)]
        public void RejectsInvalidData(string id, int size, int grams, int jars, int lids, int order)
        {
            var result = Calculate(Pallets, id, size, grams, jars, lids, order);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsFalse(result.Value.HasValue);
        }

        [TestCase(null, Outcome.Unknown)]
        [TestCase((CargoFit.Feature)8, Outcome.Unknown)]
        [TestCase(CargoFit.Feature.None, Outcome.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, Outcome.Incompatible)]
        public void ChecksCourseBeforeDivision(CargoFit.Feature? declared, Outcome expected)
        {
            var result = Calculate(declared, null, 0, 1, 1, 1, 1);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Value.HasValue);
        }

        [TestCase(1L, long.MaxValue, 0L)]
        [TestCase(2L, long.MaxValue / 2, 1L)]
        [TestCase(long.MaxValue, 1L, 0L)]
        public void CapsBeforeMultiplication(long size, long filled, long left)
        {
            const long max = long.MaxValue;
            var result = Calculate(Pallets, "A", size, max, max, max, max);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(filled, result.Value.Value.Filled);
            Assert.AreEqual(left, result.Value.Value.RemainingGrams);
        }
    }
}
