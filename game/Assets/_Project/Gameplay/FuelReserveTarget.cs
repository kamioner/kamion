using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public readonly struct FuelReserveTarget
    {
        public double AddedLitres { get; }
        public double FinalLitres { get; }
        public double ShortfallLitres { get; }
        public decimal? CostPln { get; }

        private FuelReserveTarget((double AddedLitres, double FinalLitres) volume,
            double shortfallLitres, decimal? costPln)
        {
            AddedLitres = volume.AddedLitres;
            FinalLitres = volume.FinalLitres;
            ShortfallLitres = shortfallLitres;
            CostPln = costPln;
        }

        /// <summary>FinalLitres is the level just after refuelling, before departure.</summary>
        public static FuelReserveTarget Calculate(double capacityLitres, double currentLitres,
            double tripLitres, double reserveLitres, decimal? pricePlnPerLitre)
        {
            Validate(capacityLitres, nameof(capacityLitres));
            Validate(currentLitres, nameof(currentLitres));
            Validate(tripLitres, nameof(tripLitres));
            Validate(reserveLitres, nameof(reserveLitres));
            if (currentLitres > capacityLitres)
                throw new ArgumentOutOfRangeException(nameof(currentLitres));
            if (pricePlnPerLitre < 0m)
                throw new ArgumentOutOfRangeException(nameof(pricePlnPerLitre));

            double target = tripLitres + reserveLitres;
            if (double.IsInfinity(target))
                throw new OverflowException();

            double request = Math.Max(0, target - currentLitres);
            var volume = RefuelVolume.Calculate(capacityLitres, currentLitres, request);
            var quote = FuelQuote.Calculate(capacityLitres, currentLitres, request, pricePlnPerLitre);
            return new FuelReserveTarget(volume, Math.Max(0, target - capacityLitres), quote?.CostPln);
        }

        /// <summary>One result per route in input order, including ties.</summary>
        public static FuelReserveTarget[] CalculateAll(double capacityLitres, double currentLitres,
            IReadOnlyList<(double TripLitres, double ReserveLitres)> routes, decimal? pricePlnPerLitre)
        {
            if (routes == null)
                throw new ArgumentNullException(nameof(routes));

            var results = new FuelReserveTarget[routes.Count];
            for (int i = 0; i < results.Length; i++)
            {
                var route = routes[i];
                results[i] = Calculate(capacityLitres, currentLitres, route.TripLitres,
                    route.ReserveLitres, pricePlnPerLitre);
            }
            return results;
        }

        private static void Validate(double litres, string parameter)
        {
            if (litres < 0 || double.IsNaN(litres) || double.IsInfinity(litres))
                throw new ArgumentOutOfRangeException(parameter);
        }
    }
}
