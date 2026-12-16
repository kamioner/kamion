using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Indices refer to the original offers. A missing baseline precludes an upgrade.</summary>
    public readonly struct OfferUpgradeCost
    {
        public int? BaselineIndex { get; }
        public decimal? BestResultPln { get; }
        public int? UpgradeIndex { get; }
        public decimal? AdditionalBudgetPln { get; }

        OfferUpgradeCost(int? baseline, decimal? best, int? upgrade, decimal? additional)
        {
            BaselineIndex = baseline;
            BestResultPln = best;
            UpgradeIndex = upgrade;
            AdditionalBudgetPln = additional;
        }

        public static OfferUpgradeCost Calculate(IReadOnlyList<OfferMargin> offers, decimal budgetPln)
        {
            int? baseline = null;
            decimal? best = null;
            for (int i = 0; i < offers.Count; i++)
            {
                var offer = offers[i];
                if (offer.FuelCostPln <= budgetPln && offer.ResultPln is decimal result
                    && (!best.HasValue || result > best.Value))
                {
                    best = result;
                    baseline = i;
                }
            }

            if (!best.HasValue)
                return default;

            // Compare against the final best result, even if it appeared last.
            int? upgrade = null;
            decimal? cheapest = null;
            for (int i = 0; i < offers.Count; i++)
            {
                var offer = offers[i];
                if (offer.FuelCostPln is decimal cost && cost > budgetPln
                    && (!cheapest.HasValue || cost < cheapest.Value) && offer.ResultPln > best)
                {
                    cheapest = cost;
                    upgrade = i;
                }
            }

            return new OfferUpgradeCost(baseline, best, upgrade, cheapest - budgetPln);
        }
    }
}
