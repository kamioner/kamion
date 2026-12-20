using NUnit.Framework;
using Game.Gameplay;
using M = Game.Gameplay.ReliefMapMargin;

namespace Game.Tests.EditMode
{
    // All fictional inputs are WORKING_VALUE.
    public class B8814Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static M.Offer Route(string id, params long[] legs) => new M.Offer(id, 100, 0, legs);

        [Test]
        public void RoundsOnceAfterSummingAndIncludesFees()
        {
            var r = M.Compare(Pallets, new M.Offer("A", 200, 30, new long[] { 2, 3 }), Route("B", 4), 100);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(M.Status.Compared, r.State);
            var c = r.Result.Value;
            Assert.AreEqual(169L, c.FirstMarginGr);
            Assert.AreEqual(100L, c.SecondMarginGr);
            Assert.AreEqual(69L, c.DifferenceGr);
            Assert.AreEqual(false, c.IsTie);
            Assert.AreEqual("A", c.PreferredId);
        }

        [Test]
        public void LowerFuelCostReducesLoss()
        {
            var c = M.Compare(Pallets, Route("A", 1000), Route("B", 800), 500).Result.Value;
            Assert.AreEqual(-400L, c.FirstMarginGr);
            Assert.AreEqual(-300L, c.SecondMarginGr);
            Assert.AreEqual(-100L, c.DifferenceGr);
            Assert.AreEqual("B", c.PreferredId);
        }

        [Test]
        public void TieIsOrdinalAndRepeatableWithoutMutatingLegs()
        {
            long[] legs = { 6, 5 };
            var a = Route("a", legs);
            var b = Route("Z", 11);
            var c = M.Compare(Pallets, a, b, 100).Result.Value;
            Assert.AreEqual(true, c.IsTie);
            Assert.AreEqual(0L, c.DifferenceGr);
            Assert.AreEqual("Z", c.PreferredId);
            Assert.AreEqual(c, M.Compare(Pallets, a, b, 100).Result.Value);
            Assert.AreEqual(c, M.Compare(Pallets, b, a, 100).Result.Value);
            Assert.AreEqual(6L, legs[0]);
            Assert.AreEqual(5L, legs[1]);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = M.Compare(null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(M.Status.Blocked, unknown.State);
            Assert.AreEqual(false, unknown.Result.HasValue);
            var blocked = M.Compare(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(M.Status.Blocked, blocked.State);
            Assert.AreEqual(false, blocked.Result.HasValue);
        }

        private static void Invalid(M.Offer a, M.Offer b, int price = 1000)
        {
            var r = M.Compare(Pallets, a, b, price);
            Assert.AreEqual(M.Status.InvalidData, r.State);
            Assert.AreEqual(false, r.Result.HasValue);
        }

        [Test]
        public void RejectsMalformedOffersAndPrices()
        {
            var a = Route("A", 0);
            Invalid(null, a);
            Invalid(a, Route("A", 1));
            Invalid(a, Route(" ", 1));
            Invalid(a, Route("B", null));
            Invalid(a, Route("B"));
            Invalid(a, Route("B", 5, -1));
            Invalid(a, new M.Offer("B", -1, 0, new long[] { 0 }));
            Invalid(a, new M.Offer("B", 1, -1, new long[] { 0 }));
            Invalid(a, Route("B", 1), 0);
            Invalid(a, Route("B", 1), -1);
        }

        [Test]
        public void ChecksSumCostMarginAndDifferenceWithoutPrematureOverflow()
        {
            var a = Route("A", 0);
            var b = Route("B", long.MaxValue);
            Assert.AreEqual(long.MaxValue, M.Compare(Pallets, a, b, 1000).Result.Value.DifferenceGr);
            Invalid(a, Route("B", long.MaxValue, 1));
            Invalid(a, b, 1001);
            Invalid(a, new M.Offer("B", 0, 2, new[] { long.MaxValue }));
            Invalid(a, new M.Offer("B", 0, 0, new[] { long.MaxValue }));
        }
    }
}
