namespace Game.Gameplay
{
    public enum QuoteCostDirection
    {
        Unavailable,
        FirstCheaper,
        SecondCheaper,
        Tie
    }

    public static class QuoteCostDirectionExtensions
    {
        /// <summary>CostDeltaPln is the second cost minus the first, before rounding.</summary>
        public static (QuoteCostDirection Direction, string Message) GetCostDirection(
            this QuoteAvailability availability)
        {
            var comparison = availability.Comparison;
            if (!comparison.HasValue)
                return (QuoteCostDirection.Unavailable, availability.Message);

            decimal delta = comparison.Value.CostDeltaPln;
            var direction = delta > 0m ? QuoteCostDirection.FirstCheaper
                : delta < 0m ? QuoteCostDirection.SecondCheaper
                : QuoteCostDirection.Tie;
            return (direction, availability.Message);
        }
    }
}
