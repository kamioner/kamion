using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FuelPlanReplay
    {
        /// <summary>
        /// FailedLegNumber is one-based, or null on completion. A failed leg keeps
        /// its purchase but consumes nothing. Missing price leaves CostPln null.
        /// </summary>
        public static (int? FailedLegNumber, double RemainingLitres, double ShortfallLitres, decimal? CostPln)
            Calculate(double capacityLitres, double currentLitres, decimal? pricePlnPerLitre,
                IReadOnlyList<(double RequestedLitres, double ConsumptionLitres)> legs)
        {
            if (legs == null) throw new ArgumentNullException(nameof(legs));
            ValidateVolume(capacityLitres, nameof(capacityLitres));
            ValidateVolume(currentLitres, nameof(currentLitres));
            if (currentLitres > capacityLitres) throw new ArgumentOutOfRangeException(nameof(currentLitres));
            if (pricePlnPerLitre < 0m) throw new ArgumentOutOfRangeException(nameof(pricePlnPerLitre));

            // Validate the entire input, including legs beyond a possible fuel stop.
            for (int i = 0; i < legs.Count; i++)
            {
                var leg = legs[i];
                ValidateVolume(leg.RequestedLitres, nameof(legs));
                ValidateVolume(leg.ConsumptionLitres, nameof(legs));
            }

            decimal? cost = pricePlnPerLitre.HasValue ? 0m : (decimal?)null;
            for (int i = 0; i < legs.Count; i++)
            {
                var leg = legs[i];
                var quote = FuelQuote.Calculate(capacityLitres, currentLitres, leg.RequestedLitres, pricePlnPerLitre);
                cost += quote?.CostPln;
                currentLitres = RefuelVolume.Calculate(capacityLitres, currentLitres, leg.RequestedLitres).FinalLitres;
                if (leg.ConsumptionLitres > currentLitres)
                    return (i + 1, currentLitres, leg.ConsumptionLitres - currentLitres, cost);

                currentLitres -= leg.ConsumptionLitres;
            }
            return (null, currentLitres, 0d, cost);
        }

        private static void ValidateVolume(double litres, string parameter)
        {
            if (litres < 0 || double.IsNaN(litres) || double.IsInfinity(litres))
                throw new ArgumentOutOfRangeException(parameter);
        }
    }
}
