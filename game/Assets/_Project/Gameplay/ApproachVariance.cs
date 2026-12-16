namespace Game.Gameplay
{
    /// <summary>Fuel estimates for the planned and measured approaches to the same ramp.</summary>
    public readonly struct ApproachVariance
    {
        public decimal? PlannedCostPln { get; }
        public decimal? MeasuredCostPln { get; }
        public decimal? DifferencePln => MeasuredCostPln - PlannedCostPln;

        ApproachVariance(EmptyLegComparison costs)
        {
            PlannedCostPln = costs.FuelCostAPln;
            MeasuredCostPln = costs.FuelCostBPln;
        }

        /// <summary>Pass the configured fuel price and null for a missing measurement.</summary>
        public static ApproachVariance Calculate(double? plannedKm, double? measuredKm,
            double? litresPer100Km, decimal? pricePlnPerLitre)
        {
            return new ApproachVariance(EmptyLegComparison.Calculate(
                plannedKm, measuredKm, litresPer100Km, pricePlnPerLitre));
        }
    }
}
