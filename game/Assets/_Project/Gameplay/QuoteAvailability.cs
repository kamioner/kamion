namespace Game.Gameplay
{
    /// <summary>Shared comparison state for both skins. A price list version is optional.</summary>
    public sealed class QuoteAvailability
    {
        public (bool LitresChanged, bool RateChanged, decimal CostDeltaPln)? Comparison { get; }
        public bool CanCompare => Comparison.HasValue;
        public string Message { get; }

        private QuoteAvailability(QuoteArchive first, QuoteArchive second)
        {
            Comparison = QuoteArchive.Compare(first, second);
            if (first == null)
                Message = second == null ? "Brakuje obu wycen." : "Brakuje pierwszej wyceny.";
            else
                Message = second == null ? "Brakuje drugiej wyceny." : string.Empty;
        }

        public static QuoteAvailability Evaluate(QuoteArchive first, QuoteArchive second) =>
            new QuoteAvailability(first, second);
    }
}
