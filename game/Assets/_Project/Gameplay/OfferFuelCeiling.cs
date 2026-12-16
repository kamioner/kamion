using System.Collections.Generic;

namespace Game.Gameplay
{
    public enum OfferFuelStatus
    {
        MissingEstimate,
        WithinLimit,
        OverLimit,
        UnreachableTarget
    }

    public readonly struct OfferFuelCeiling
    {
        // A negative limit measures the gap even if fuel were free.
        public decimal LimitPln { get; }
        public decimal? HeadroomPln { get; }
        public OfferFuelStatus Status { get; }

        OfferFuelCeiling(OfferMargin margin, decimal targetProfitPln)
        {
            LimitPln = margin.PaymentPln - targetProfitPln;
            HeadroomPln = LimitPln - margin.FuelCostPln;
            if (LimitPln < 0m)
                Status = OfferFuelStatus.UnreachableTarget;
            else if (!HeadroomPln.HasValue)
                Status = OfferFuelStatus.MissingEstimate;
            else
                Status = HeadroomPln.Value < 0m ? OfferFuelStatus.OverLimit : OfferFuelStatus.WithinLimit;
        }

        public static OfferFuelCeiling Calculate(OfferMargin margin, decimal targetProfitPln)
            => new OfferFuelCeiling(margin, targetProfitPln);

        public static OfferFuelCeiling[] CalculateAll(IReadOnlyList<OfferMargin> margins, decimal targetProfitPln)
        {
            var results = new OfferFuelCeiling[margins.Count];
            for (int i = 0; i < results.Length; i++)
                results[i] = Calculate(margins[i], targetProfitPln);
            return results;
        }
    }
}
