using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.QuarryBucket;

namespace Game.Tests.EditMode
{
    public class B2505Tests
    {
        // WORKING_VALUE: all declarations, masses and simulation minutes are synthetic.
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void LoadsWholeAndPartialBuckets()
        {
            Assert.AreEqual((Status.Success, 2L, 500L, 3L, 11L, 111L),
                Calculate(Bulk, 2500, 1000, 2, 3, 100, 111));
            Assert.AreEqual((Status.Success, 2L, 0L, 2L, 8L, 108L),
                Calculate(Bulk, 2000, 1000, 2, 3, 100, 108));
            Assert.AreEqual((Status.Success, 0L, 500L, 1L, 5L, 105L),
                Calculate(Bulk, 500, 1000, 2, 3, 100, 105));
            Assert.AreEqual(Status.NoSolution, Calculate(Bulk, 2500, 1000, 2, 3, 100, 110).Outcome);
        }

        [Test]
        public void RequiresCompatibleDeclaration()
        {
            Assert.AreEqual((Status.Unknown, 0L, 0L, 0L, 0L, 0L),
                Calculate(null, 2500, 1000, 2, 3, 100, 111));
            Assert.AreEqual((Status.Incompatible, 0L, 0L, 0L, 0L, 0L),
                Calculate(CargoFit.Feature.None, 2500, 1000, 2, 3, 100, 111));
        }

        [Test]
        public void ChecksRangesAndOverflow()
        {
            const long max = long.MaxValue;
            Assert.AreEqual(Status.InvalidInput, Calculate(Bulk, 0, 1, 0, 1, 0, 1).Outcome);
            Assert.AreEqual(Status.InvalidInput, Calculate(Bulk, 1, 0, 0, 1, 0, 1).Outcome);
            Assert.AreEqual(Status.InvalidInput, Calculate(Bulk, 1, 1, -1, 1, 0, 1).Outcome);
            Assert.AreEqual(Status.InvalidInput, Calculate(Bulk, 1, 1, 0, 0, 0, 1).Outcome);
            Assert.AreEqual(Status.InvalidInput, Calculate(Bulk, 1, 1, 0, 1, -1, 1).Outcome);
            Assert.AreEqual(Status.InvalidInput, Calculate(Bulk, 1, 1, 0, 1, 1, 1).Outcome);
            Assert.AreEqual(Status.InvalidInput, Calculate(Bulk, max, 1, 0, 2, 0, max).Outcome);
            Assert.AreEqual(Status.InvalidInput, Calculate(Bulk, 1, 1, 1, 1, max - 1, max).Outcome);
            Assert.AreEqual((Status.Success, max, 0L, max, max, max),
                Calculate(Bulk, max, 1, 0, 1, 0, max));
        }
    }
}
