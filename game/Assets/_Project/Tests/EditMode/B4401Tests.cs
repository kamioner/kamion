using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CeramicCartons;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic areas, reserve rates and product IDs.
    public sealed class B4401Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(2000000L, 100, 1100000L, 2L, 0L, 0)]
        [TestCase(2000001L, 0, 1000000L, 3L, 999999L, 0)]
        [TestCase(2000001L, 100, 1100000L, 3L, 1099998L, 900)]
        [TestCase(1000L, 1, 1001L, 1L, 0L, 0)]
        [TestCase(1001L, 1, 1002L, 2L, 1001L, 999)]
        [TestCase(long.MaxValue, 0, long.MaxValue, 1L, 0L, 0)]
        public void CountsOnce(long area, int reserve, long coverage, long count, long whole, int fraction)
        {
            var result = Calculate(Pallets, area, reserve, "A", new[] { new Definition("A", coverage) });
            Assert.AreEqual(Status.Success, result.State);
            Assert.AreEqual(count, result.Cartons);
            Assert.AreEqual(whole, result.SurplusMm2);
            Assert.AreEqual(fraction, result.SurplusThousandths);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase(CargoFit.Feature.None, Status.Incompatible)]
        [TestCase(Pallets, Status.InvalidData)]
        public void ChecksFitFirst(CargoFit.Feature? declared, Status expected)
        {
            var result = Calculate(declared, -1, -1, null, null);
            Assert.AreEqual(expected, result.State);
            Assert.AreEqual(0L, result.Cartons);
        }

        [TestCase(0, 0, "A", "A", 1)]
        [TestCase(1, -1, "A", "A", 1)]
        [TestCase(1, 0, " ", "A", 1)]
        [TestCase(1, 0, "A", "", 1)]
        [TestCase(1, 0, "A", "A", 0)]
        public void RejectsBadInput(int area, int reserve, string id, string key, int coverage)
        {
            var catalog = new[] { new Definition(key, coverage) };
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, area, reserve, id, catalog).State);
        }

        [Test]
        public void RejectsDuplicateEvenAfterMatch()
        {
            var catalog = new[] { new Definition("A", 1), new Definition("A", 2) };
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, 1, 0, "A", catalog).State);
        }

        [Test]
        public void SelectsOrdinalWithoutChangingCatalog()
        {
            var catalog = new[] { new Definition("a", 1), new Definition("A", 2) };
            Assert.AreEqual(Status.NoSolution, Calculate(Pallets, 2, 0, "B", catalog).State);
            Assert.AreEqual(1L, Calculate(Pallets, 2, 0, "A", catalog).Cartons);
            Assert.AreEqual(1L, Calculate(Pallets, 2, 0, "A", catalog).Cartons);
            Assert.AreEqual("a", catalog[0].Id);
        }

        [Test]
        public void DetectsCountOverflow()
        {
            var catalog = new[] { new Definition("A", 1) };
            Assert.AreEqual(Status.Overflow, Calculate(Pallets, long.MaxValue, int.MaxValue, "A", catalog).State);
        }
    }
}
