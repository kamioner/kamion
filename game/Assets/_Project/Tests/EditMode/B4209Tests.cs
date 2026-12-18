using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ApiaryJarRun;

namespace Game.Tests
{
    // B-4209. Sample weights and stocks are WORKING_VALUE.
    public sealed class B4209Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(1001L, 500L, 4L, 5L, 6L, 2L, 1L, Blocker.Honey)]
        [TestCase(2500L, 500L, 4L, 2L, 2L, 2L, 1500L, Blocker.Lids | Blocker.Labels)]
        [TestCase(999L, 100L, 1L, 4L, 3L, 1L, 899L, Blocker.Glass)]
        [TestCase(500L, 500L, 1L, 1L, 1L, 1L, 0L,
            Blocker.Glass | Blocker.Honey | Blocker.Labels | Blocker.Lids)]
        [TestCase(499L, 500L, 1L, 1L, 1L, 0L, 499L, Blocker.Honey)]
        [TestCase(500L, 500L, 1L, 0L, 0L, 0L, 500L, Blocker.Lids | Blocker.Labels)]
        [TestCase(long.MaxValue, 1L, long.MaxValue, long.MaxValue, long.MaxValue,
            long.MaxValue, 0L, Blocker.Glass | Blocker.Honey | Blocker.Labels | Blocker.Lids)]
        public void AccountsForEveryResource(long grams, long size, long glass, long lids,
            long labels, long count, long left, Blocker blockers)
        {
            var result = Calculate(Pallets | CargoFit.Feature.Refrigeration, grams, size, glass, lids, labels);
            Assert.AreEqual(count == 0 ? Status.NoSolution : Status.Completed, result.State);
            Assert.AreEqual(count, result.FullJars);
            Assert.AreEqual(left, result.HoneyGramsLeft);
            Assert.AreEqual(glass - count, result.GlassLeft);
            Assert.AreEqual(lids - count, result.LidsLeft);
            Assert.AreEqual(labels - count, result.LabelsLeft);
            Assert.AreEqual(blockers, result.Blockers);
        }

        [TestCase(-1, 1, 1, 1, 1)]
        [TestCase(1, 0, 1, 1, 1)]
        [TestCase(1, -1, 1, 1, 1)]
        [TestCase(1, 1, -1, 1, 1)]
        [TestCase(1, 1, 1, -1, 1)]
        [TestCase(1, 1, 1, 1, -1)]
        public void RejectsInvalidData(int grams, int size, int glass, int lids, int labels)
        {
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, grams, size, glass, lids, labels).State);
        }

        [Test]
        public void ChecksCargoBeforeValidationOrDivision()
        {
            Assert.AreEqual(Status.Unknown, Calculate(null, 1, 0, 1, 1, 1).State);
            Assert.AreEqual(Status.Unknown, Calculate(Pallets | (CargoFit.Feature)8, 1, 0, 1, 1, 1).State);
            Assert.AreEqual(Status.Incompatible, Calculate(CargoFit.Feature.None, 1, 0, 1, 1, 1).State);
        }
    }
}
