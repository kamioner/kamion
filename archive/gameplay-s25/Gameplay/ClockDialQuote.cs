using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialQuote
    {
        public readonly struct Route
        {
            public readonly long FuelMl;
            public readonly long TollGr;

            public Route(long fuelMl, long tollGr)
            {
                FuelMl = fuelMl;
                TollGr = tollGr;
            }
        }

        public readonly struct Offer
        {
            public readonly string Id;
            public readonly long FreightGr;
            public readonly Route ReturnRoute;

            public Offer(string id, long freightGr, Route returnRoute)
            {
                Id = id;
                FreightGr = freightGr;
                ReturnRoute = returnRoute;
            }
        }

        // No quote for a blocked vehicle. A valid empty return has no offer ID and zero gain.
        public static (CargoFit.Verdict Status, (string OfferId, long GainGr)? Quote) Choose(
            CargoFit.Feature? declared, Route empty, int priceGrPerLitre, IReadOnlyList<Offer> offers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (offers == null) throw new ArgumentNullException(nameof(offers));
            if (priceGrPerLitre < 0) throw new ArgumentOutOfRangeException(nameof(priceGrPerLitre));

            long baseline = Cost(empty, priceGrPerLitre);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestGain = 0;
            foreach (var offer in offers)
            {
                if (string.IsNullOrWhiteSpace(offer.Id) || !ids.Add(offer.Id))
                    throw new ArgumentException("Expected unique, nonblank IDs.", nameof(offers));
                if (offer.FreightGr < 0) throw new ArgumentOutOfRangeException(nameof(offers));

                long extra = Cost(offer.ReturnRoute, priceGrPerLitre) - baseline;
                long gain = checked(offer.FreightGr - extra);
                if (gain > bestGain || (gain == bestGain && gain > 0 &&
                    string.CompareOrdinal(offer.Id, bestId) < 0))
                {
                    bestId = offer.Id;
                    bestGain = gain;
                }
            }

            return (fit.Status, (bestId, bestGain));
        }

        private static long Cost(Route route, int priceGrPerLitre)
        {
            if (route.FuelMl < 0 || route.TollGr < 0)
                throw new ArgumentOutOfRangeException(nameof(route));

            // Round each complete route before subtraction. Decimal fits long * int exactly.
            decimal fuelGr = decimal.Round((decimal)route.FuelMl * priceGrPerLitre / 1000m,
                0, MidpointRounding.AwayFromZero);
            return checked((long)fuelGr + route.TollGr);
        }
    }
}
