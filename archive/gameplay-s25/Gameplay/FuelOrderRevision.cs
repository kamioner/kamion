using System;

namespace Game.Gameplay
{
    public static class FuelOrderRevision
    {
        /// <summary>Requotes one order at the same rate. Deltas are after minus before.
        /// Returns null without a price. Both tank levels must be within capacity.</summary>
        public static (double DeltaLitres, decimal CostDeltaPln, bool LitresChanged)? Calculate(
            double capacityLitres, double beforeLitres, double afterLitres,
            double requestedLitres, decimal? pricePlnPerLitre)
        {
            ValidateVolume(capacityLitres, nameof(capacityLitres));
            ValidateVolume(beforeLitres, nameof(beforeLitres), capacityLitres);
            ValidateVolume(afterLitres, nameof(afterLitres), capacityLitres);
            ValidateVolume(requestedLitres, nameof(requestedLitres));
            if (pricePlnPerLitre < 0m)
                throw new ArgumentOutOfRangeException(nameof(pricePlnPerLitre));

            var before = FuelQuote.Calculate(capacityLitres, beforeLitres, requestedLitres, pricePlnPerLitre);
            var after = FuelQuote.Calculate(capacityLitres, afterLitres, requestedLitres, pricePlnPerLitre);
            if (!before.HasValue || !after.HasValue)
                return null;

            return (after.Value.AddedLitres - before.Value.AddedLitres,
                after.Value.CostPln - before.Value.CostPln,
                after.Value.AddedLitres != before.Value.AddedLitres);
        }

        private static void ValidateVolume(double litres, string name, double maximum = double.MaxValue)
        {
            if (double.IsNaN(litres) || litres < 0 || litres > maximum)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
