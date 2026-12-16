namespace Game.Gameplay
{
    /// <summary>One immutable quote. Keep the instance to replay it without consulting current prices.</summary>
    public sealed class QuoteArchive
    {
        public string PriceListVersion { get; }
        public bool HasVersion => PriceListVersion != null;
        public string Currency => "PLN";
        public decimal AddedLitres { get; }
        public decimal PricePlnPerLitre { get; }
        public decimal CostPln => Result.CostPln;
        public (double AddedLitres, decimal CostPln) Result { get; }

        private QuoteArchive(string version, decimal price, (double AddedLitres, decimal CostPln) result)
        {
            PriceListVersion = string.IsNullOrWhiteSpace(version) ? null : version;
            PricePlnPerLitre = price;
            AddedLitres = (decimal)result.AddedLitres;
            Result = result;
        }

        /// <summary>Compares archived values. Cost delta is after minus before, even for the same price list.</summary>
        public static (bool LitresChanged, bool RateChanged, decimal CostDeltaPln)? Compare(
            QuoteArchive before, QuoteArchive after)
        {
            if (before == null || after == null)
                return null;

            return (before.AddedLitres != after.AddedLitres,
                before.PricePlnPerLitre != after.PricePlnPerLitre,
                after.CostPln - before.CostPln);
        }

        /// <summary>Returns null when the supplied price is missing.</summary>
        public static QuoteArchive Capture(double capacityLitres, double currentLitres,
            double requestedLitres, decimal? pricePlnPerLitre, string priceListVersion)
        {
            var result = FuelQuote.Calculate(capacityLitres, currentLitres, requestedLitres, pricePlnPerLitre);
            return result.HasValue
                ? new QuoteArchive(priceListVersion, pricePlnPerLitre.Value, result.Value)
                : null;
        }
    }
}
