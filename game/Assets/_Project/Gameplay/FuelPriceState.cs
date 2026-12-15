namespace Game.Gameplay
{
    public enum FuelPriceKind { MissingPrice, NegativePrice, NoRoom, Free, Paid }

    /// <summary>Describes a quote for a receipt. Does not authorize a purchase.</summary>
    public readonly struct FuelPriceState
    {
        public FuelPriceKind Kind { get; }
        public string PriceListVersion { get; }
        public QuoteArchive Quote { get; }

        private FuelPriceState(FuelPriceKind kind, string version, QuoteArchive quote = null)
        {
            Kind = kind;
            PriceListVersion = string.IsNullOrWhiteSpace(version) ? null : version;
            Quote = quote;
        }

        public static FuelPriceState Classify(double capacityLitres, double currentLitres,
            double requestedLitres, decimal? pricePlnPerLitre, string priceListVersion)
        {
            if (!pricePlnPerLitre.HasValue)
                return new FuelPriceState(FuelPriceKind.MissingPrice, priceListVersion);
            if (pricePlnPerLitre.Value < 0m)
                return new FuelPriceState(FuelPriceKind.NegativePrice, priceListVersion);

            var quote = QuoteArchive.Capture(capacityLitres, currentLitres, requestedLitres,
                pricePlnPerLitre, priceListVersion);
            var kind = quote.Result.AddedLitres <= 0 ? FuelPriceKind.NoRoom
                : quote.PricePlnPerLitre == 0m ? FuelPriceKind.Free : FuelPriceKind.Paid;
            return new FuelPriceState(kind, quote.PriceListVersion, quote);
        }
    }
}
