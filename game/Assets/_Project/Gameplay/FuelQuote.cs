namespace Game.Gameplay
{
    public static class FuelQuote
    {
        /// <summary>Returns the unrounded cost of the fuel that fits, or null if the price is missing.</summary>
        public static (double AddedLitres, decimal CostPln)? Calculate(
            double capacityLitres, double currentLitres, double requestedLitres, decimal? pricePlnPerLitre)
        {
            if (!pricePlnPerLitre.HasValue)
                return null;

            double litres = RefuelVolume.Calculate(capacityLitres, currentLitres, requestedLitres).AddedLitres;
            return (litres, (decimal)litres * pricePlnPerLitre.Value);
        }
    }
}
