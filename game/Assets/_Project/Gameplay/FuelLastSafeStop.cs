using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FuelLastSafeStop
    {
        /// <summary>
        /// Returns the zero-based index of the furthest safe stop (first on ties),
        /// or null if none is reachable. Consumption is cumulative and nondecreasing.
        /// Missing price leaves only CostPln unknown.
        /// </summary>
        public static (int StationIndex, double ArrivalLitres, double AddedLitres, decimal? CostPln)?
            Calculate(double capacityLitres, double currentLitres, double reserveLitres,
                IReadOnlyList<double> consumedLitres, decimal? pricePlnPerLitre)
        {
            if (consumedLitres == null)
                throw new ArgumentNullException(nameof(consumedLitres));
            ValidateVolume(capacityLitres, nameof(capacityLitres));
            ValidateVolume(currentLitres, nameof(currentLitres));
            ValidateVolume(reserveLitres, nameof(reserveLitres));
            if (currentLitres > capacityLitres)
                throw new ArgumentOutOfRangeException(nameof(currentLitres));
            if (pricePlnPerLitre < 0)
                throw new ArgumentOutOfRangeException(nameof(pricePlnPerLitre));

            int selected = -1;
            double arrival = 0;
            double previous = -1;
            for (int i = 0; i < consumedLitres.Count; i++)
            {
                double used = consumedLitres[i];
                ValidateVolume(used, nameof(consumedLitres));
                if (used < previous)
                    throw new ArgumentException("Consumption must not decrease.", nameof(consumedLitres));

                double remaining = currentLitres - used;
                if (used > previous && remaining >= reserveLitres)
                {
                    selected = i;
                    arrival = remaining;
                }
                previous = used;
            }

            if (selected < 0)
                return null;

            double requested = capacityLitres - arrival;
            var quote = FuelQuote.Calculate(capacityLitres, arrival, requested, pricePlnPerLitre);
            double added = quote?.AddedLitres
                ?? RefuelVolume.Calculate(capacityLitres, arrival, requested).AddedLitres;
            return (selected, arrival, added, quote?.CostPln);
        }

        private static void ValidateVolume(double litres, string parameter)
        {
            if (litres < 0 || double.IsNaN(litres) || double.IsInfinity(litres))
                throw new ArgumentOutOfRangeException(parameter);
        }
    }
}
