using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FencingCorners;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B5103Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void KeepsHalvesWithinSeries()
        {
            var stock = new[] { new Series("a", 3, 1), new Series("A", 1, 3) };
            var (status, result) = Count(stock, 4, Pallets);
            Assert.AreEqual(Status.Shortage, status);
            Assert.AreEqual(2, result.Sets);
            Assert.AreEqual(2, result.Missing);
            Assert.AreEqual(2, result.ExtraLeft);
            Assert.AreEqual(2, result.ExtraRight);
            var first = result.BySeries[0];
            var second = result.BySeries[1];
            Assert.AreEqual(("A", 1L, 0L, 2L), (first.Id, first.Sets, first.ExtraLeft, first.ExtraRight));
            Assert.AreEqual(("a", 1L, 2L, 0L), (second.Id, second.Sets, second.ExtraLeft, second.ExtraRight));
            Assert.AreEqual("a", stock[0].Id);
        }

        [TestCase(0)]
        [TestCase(long.MaxValue)]
        public void CountsFullStockEvenForSmallerOrder(long requested)
        {
            var (status, result) = Count(new[] { new Series("A", long.MaxValue, long.MaxValue) },
                requested, Pallets | CargoFit.Feature.Refrigeration);
            Assert.AreEqual(Status.Fulfilled, status);
            Assert.AreEqual(long.MaxValue, result.Sets);
            Assert.AreEqual(0, result.Missing);
        }

        [Test]
        public void EmptyStockGivesFullShortage()
        {
            var (status, result) = Count(new Series[0], 4, Pallets);
            Assert.AreEqual(Status.Shortage, status);
            Assert.AreEqual(4, result.Missing);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase(CargoFit.Feature.None, Status.Incompatible)]
        public void RefusalHasNoResult(CargoFit.Feature? declared, Status expected)
        {
            var outcome = Count(new[] { new Series("A", 1, 1) }, 1, declared);
            Assert.AreEqual(expected, outcome.Status);
            Assert.IsNull(outcome.Result);
        }

        [TestCase("A", 0, 0, 1)]
        [TestCase(" ", 0, 0, 1)]
        [TestCase(null, 0, 0, 1)]
        [TestCase("B", -1, 0, 1)]
        [TestCase("B", 0, -1, 1)]
        [TestCase("B", 0, 0, -1)]
        public void RejectsInvalidInput(string id, long left, long right, long requested)
        {
            Invalid(Count(new[] { new Series("A", 1, 1), new Series(id, left, right) }, requested, Pallets));
        }

        [Test]
        public void RejectsMissingStock() => Invalid(Count(null, 1, Pallets));

        [TestCase(long.MaxValue, long.MaxValue)]
        [TestCase(long.MaxValue, 0)]
        [TestCase(0, long.MaxValue)]
        public void RejectsOverflow(long left, long right)
        {
            Invalid(Count(new[] { new Series("A", left, right), new Series("B", left, right) }, 1, Pallets));
        }

        private static void Invalid((Status Status, Result Result) outcome)
        {
            Assert.AreEqual(Status.InvalidData, outcome.Status);
            Assert.IsNull(outcome.Result);
        }
    }
}
