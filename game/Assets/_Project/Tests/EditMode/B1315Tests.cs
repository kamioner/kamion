using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1315Tests
    {
        // WORKING_VALUE: one litre makes the supplied price equal to the trip cost.
        static OfferMargin Row(decimal payment, decimal? cost) =>
            OfferMargin.Calculate(payment, 100, 0, 1, cost);

        static OfferMargin[] Offers() => new[] { Row(50, 20), Row(55, 25), Row(61, 30) };

        [Test]
        public void EqualNetDoesNotImproveResult() => Check(Offers(), 20, 0, 30, 2, 10);

        [Test]
        public void BelowMinimumHasNoBaseline() => Check(Offers(), 10, null, null, null, null);

        [Test]
        public void TiedBaselineKeepsFirstAndUsesFullBudget() => Check(Offers(), 25, 0, 30, 2, 5);

        [Test]
        public void BestAlreadyAffordable() => Check(Offers(), 30, 2, 31, null, null);

        [Test]
        public void EmptyHasNoBaseline() =>
            Check(System.Array.Empty<OfferMargin>(), 20, null, null, null, null);

        [Test]
        public void UnknownCostCannotImproveResult() =>
            Check(new[] { Row(999, null), Row(55, 25), Row(50, 20) }, 20, 2, 30, null, null);

        [Test]
        public void LossCanImproveAndFirstCheapestWins() =>
            Check(new[] { Row(999, null), Row(90, 40), Row(23, 22.01m), Row(80, 22.01m),
                Row(1, 10), Row(19, 20) }, 21.99m, 5, -1, 2, 0.02m);

        static void Check(OfferMargin[] input, decimal budget, int? baseline, decimal? best,
            int? upgrade, decimal? extra)
        {
            var before = (OfferMargin[])input.Clone();
            var result = OfferUpgradeCost.Calculate(input, budget);
            Assert.That(result.BaselineIndex, Is.EqualTo(baseline));
            Assert.That(result.BestResultPln, Is.EqualTo(best));
            Assert.That(result.UpgradeIndex, Is.EqualTo(upgrade));
            Assert.That(result.AdditionalBudgetPln, Is.EqualTo(extra));
            Assert.That(input, Is.EqualTo(before));
        }
    }
}
