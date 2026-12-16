using System;

namespace Game.Gameplay
{
    public readonly struct OfferMargin
    {
        public decimal PaymentPln { get; }
        public decimal? FuelCostPln { get; }
        public decimal? ResultPln => PaymentPln - FuelCostPln;
        public decimal? FuelShortfallPln => ResultPln is decimal result ? Math.Max(0m, -result) : (decimal?)null;
        public bool HasEstimate => FuelCostPln.HasValue;

        OfferMargin(decimal paymentPln, decimal? fuelCostPln)
        {
            PaymentPln = paymentPln;
            FuelCostPln = fuelCostPln;
        }

        /// <summary>Rank only offers with an estimate. Supply the configured PLN price per litre.</summary>
        public static OfferMargin Calculate(decimal paymentPln, double loadedKm, double emptyKm,
            double? litresPer100Km, decimal? pricePlnPerLitre)
        {
            var unavailable = new OfferMargin(paymentPln, null);
            if (!(litresPer100Km > 0) || !double.IsFinite(litresPer100Km.Value)
                || loadedKm < 0 || emptyKm < 0 || pricePlnPerLitre < 0)
                return unavailable;

            double litres = (loadedKm + emptyKm) * litresPer100Km.Value / 100;
            if (!double.IsFinite(litres))
                return unavailable;

            try
            {
                // Quote the entire trip, irrespective of how many tank fills it takes.
                var quote = FuelQuote.Calculate(litres, 0, litres, pricePlnPerLitre);
                return new OfferMargin(paymentPln, quote?.CostPln);
            }
            catch (OverflowException)
            {
                return unavailable;
            }
        }
    }
}
