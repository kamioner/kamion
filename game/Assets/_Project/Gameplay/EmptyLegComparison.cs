namespace Game.Gameplay
{
    public enum EmptyLegOutcome { Unavailable, ACheaper, BCheaper, Tie }

    public readonly struct EmptyLegComparison
    {
        public decimal? FuelCostAPln { get; }
        public decimal? FuelCostBPln { get; }
        public bool HasEstimateA => FuelCostAPln.HasValue;
        public bool HasEstimateB => FuelCostBPln.HasValue;
        public decimal? DifferencePln => FuelCostAPln - FuelCostBPln;
        public EmptyLegOutcome Outcome => DifferencePln switch
        {
            null => EmptyLegOutcome.Unavailable,
            < 0 => EmptyLegOutcome.ACheaper,
            > 0 => EmptyLegOutcome.BCheaper,
            _ => EmptyLegOutcome.Tie
        };

        EmptyLegComparison(decimal? costA, decimal? costB)
        {
            FuelCostAPln = costA;
            FuelCostBPln = costB;
        }

        public static EmptyLegComparison Calculate(double? emptyKmA, double? emptyKmB,
            double? litresPer100Km, decimal? pricePlnPerLitre)
        {
            decimal? Cost(double? km) => km.HasValue
                ? OfferMargin.Calculate(0m, 0d, km.Value, litresPer100Km, pricePlnPerLitre).FuelCostPln
                : null;

            return new EmptyLegComparison(Cost(emptyKmA), Cost(emptyKmB));
        }
    }
}
