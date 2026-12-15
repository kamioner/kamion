using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic distances, consumption and prices.
    public class Wave23B606Tests
    {
        [Test]
        public void SwappingOffersReversesDifferenceAndWinner()
        {
            var a = new EmptyMileage();
            a.Record(0, false);
            a.Record(10, true);
            a.Record(110, false);
            var ab = EmptyLegComparison.Calculate(a.EmptyKm, 30, 20, 6m);
            var ba = EmptyLegComparison.Calculate(30, a.EmptyKm, 20, 6m);
            Assert.AreEqual(12m, ab.FuelCostAPln);
            Assert.AreEqual(36m, ab.FuelCostBPln);
            Assert.AreEqual(-24m, ab.DifferencePln);
            Assert.AreEqual(24m, ba.DifferencePln);
            Assert.AreEqual(EmptyLegOutcome.ACheaper, ab.Outcome);
            Assert.AreEqual(EmptyLegOutcome.BCheaper, ba.Outcome);
        }

        [TestCase(10, 10, 5, 15)]
        [TestCase(10, 30, 0, 0)]
        public void EqualCostsTie(int a, int b, int price, int expected)
        {
            var pair = EmptyLegComparison.Calculate(a, b, 30, price);
            Assert.AreEqual((decimal)expected, pair.FuelCostAPln);
            Assert.AreEqual((decimal)expected, pair.FuelCostBPln);
            Assert.AreEqual(0m, pair.DifferencePln);
            Assert.AreEqual(EmptyLegOutcome.Tie, pair.Outcome);
        }

        [Test]
        public void ZeroDistanceIsFree()
        {
            var pair = EmptyLegComparison.Calculate(0, 10, 20, 6m);
            Assert.AreEqual(0m, pair.FuelCostAPln);
            Assert.AreEqual(-12m, pair.DifferencePln);
            Assert.AreEqual(EmptyLegOutcome.ACheaper, pair.Outcome);
        }

        [Test]
        public void MissingInputsNeverRankOffers()
        {
            var partial = EmptyLegComparison.Calculate(null, 10, 20, 6m);
            Assert.IsNull(partial.FuelCostAPln);
            Assert.AreEqual(12m, partial.FuelCostBPln);
            var missingPrice = EmptyLegComparison.Calculate(10, 20, 20, null);
            Assert.IsNull(missingPrice.FuelCostAPln);
            Assert.IsNull(missingPrice.FuelCostBPln);
            foreach (var pair in new[] { partial, missingPrice,
                EmptyLegComparison.Calculate(10, -1, 20, 6m),
                EmptyLegComparison.Calculate(10, 20, null, 6m) })
            {
                Assert.IsNull(pair.DifferencePln);
                Assert.AreEqual(EmptyLegOutcome.Unavailable, pair.Outcome);
            }
        }
    }
}
