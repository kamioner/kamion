using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StageFreightCircuit;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic minutes and grosze.
    public class B4315Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Offer Make(string id, long travel = 2, long service = 3,
            long open = 0, long close = 30, long revenue = 100, long cost = 20)
            => new Offer(id, travel, service, open, close, revenue, cost);

        [Test]
        public void NetBeatsGrossAndShorterTripWithoutReordering()
        {
            var offers = new[] { Make("a", 1, revenue: 200, cost: 150), Make("b", 5) };
            var result = Recommend(Pallets | CargoFit.Feature.Refrigeration, 10, offers);
            Assert.AreEqual(Status.Recommended, result.Status);
            Assert.AreEqual("b", result.OfferId);
            Assert.AreEqual(80L, result.NetGr);
            Assert.AreEqual(18L, result.FinishesAt);
            Assert.AreEqual("a", offers[0].Id);
            Assert.AreEqual("b", offers[1].Id);
        }

        [Test]
        public void WaitsAndRejectsCompletionAtOrAfterClosing()
        {
            var result = Recommend(Pallets, 10, new[] {
                Make("late", 18, revenue: 400), Make("edge", open: 27, revenue: 300),
                Make("ok", open: 26, cost: 100) });
            Assert.AreEqual(Status.Recommended, result.Status);
            Assert.AreEqual("ok", result.OfferId);
            Assert.AreEqual(26L, result.StartsAt);
            Assert.AreEqual(29L, result.FinishesAt);
            Assert.AreEqual(0L, result.NetGr);
        }

        [Test]
        public void TravelThenOrdinalRegardlessOfOrder()
        {
            var offers = new[] { Make("A", 4), Make("a"), Make("Z", open: 20) };
            Assert.AreEqual("Z", Recommend(Pallets, 0, offers).OfferId);
            System.Array.Reverse(offers);
            Assert.AreEqual("Z", Recommend(Pallets, 0, offers).OfferId);
        }

        [Test]
        public void NoSolution()
        {
            Assert.AreEqual(Status.NoRecommendation, Recommend(Pallets, 0, new Offer[0]).Status);
            Assert.AreEqual(Status.NoRecommendation, Recommend(Pallets, 30, new[] { Make("x") }).Status);
            var losses = new[] { Make("x", cost: 101), Make("y", cost: long.MaxValue) };
            var result = Recommend(Pallets, 0, losses);
            Assert.AreEqual(Status.NoRecommendation, result.Status);
            Assert.IsNull(result.OfferId);
        }

        [Test]
        public void FitBeforeValidation()
        {
            Assert.AreEqual(Status.Unknown, Recommend(null, -1, null).Status);
            Assert.AreEqual(Status.Unknown, Recommend((CargoFit.Feature)8, -1, null).Status);
            Assert.AreEqual(Status.Incompatible, Recommend(CargoFit.Feature.None, -1, null).Status);
            Assert.AreEqual(Status.InvalidData, Recommend(Pallets, -1, null).Status);
        }

        [Test]
        public void InvalidDefinitionsInvalidateWholeSet()
        {
            Assert.AreEqual(Status.InvalidData, Recommend(Pallets, 0, null).Status);
            Assert.AreEqual(Status.InvalidData, Recommend(Pallets, -1, new Offer[0]).Status);
            foreach (var bad in new[] {
                Make(null), Make(""), Make(" "), Make("ok", close: 1), Make("x", -1),
                Make("x", service: -1), Make("x", open: -1), Make("x", open: 30),
                Make("x", open: 31), Make("x", revenue: -1), Make("x", cost: -1) })
            {
                var result = Recommend(Pallets, 0, new[] { Make("ok"), bad });
                Assert.AreEqual(Status.InvalidData, result.Status);
                Assert.IsNull(result.OfferId);
            }
        }

        [Test]
        public void ArithmeticLimits()
        {
            const long max = long.MaxValue;
            Assert.AreEqual(Status.InvalidData, Recommend(Pallets, 1, new[] { Make("x", max) }).Status);
            Assert.AreEqual(Status.InvalidData, Recommend(Pallets, 0,
                new[] { Make("x", open: max - 1, close: max) }).Status);
            var result = Recommend(Pallets, max - 6, new[] { Make("x", close: max, revenue: max, cost: 0) });
            Assert.AreEqual(max - 1, result.FinishesAt);
            Assert.AreEqual(max, result.NetGr);
        }
    }
}
