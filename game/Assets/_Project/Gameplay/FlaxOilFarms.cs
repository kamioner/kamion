using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FlaxOilFarms
    {
        // Arrival includes travel to this farm. Times use a continuous simulation clock.
        public readonly struct Offer
        {
            public readonly string Id;
            public readonly int Pallets;
            public readonly long NetGrams, DetourMeters, Arrival, Opens, Closes, LoadingMinutes;

            public Offer(string id, int pallets, long netGrams, long detourMeters,
                long arrival, long opens, long closes, long loadingMinutes)
            {
                Id = id;
                Pallets = pallets;
                NetGrams = netGrams;
                DetourMeters = detourMeters;
                Arrival = arrival;
                Opens = opens;
                Closes = closes;
                LoadingMinutes = loadingMinutes;
            }
        }

        public readonly struct Pickup
        {
            public readonly Offer Offer;
            public readonly long Start, Finish;
            public long WaitingMinutes => Start - Offer.Arrival;

            internal Pickup(Offer offer, long start)
            {
                Offer = offer;
                Start = start;
                Finish = checked(start + offer.LoadingMinutes);
            }
        }

        // Compatible with no pickup means infeasible. Malformed input throws.
        public static (CargoFit.Verdict Verdict, Pickup? Result) Choose(
            CargoFit.Feature? declared, int freeSlots, IReadOnlyList<Offer> offers)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);
            if (freeSlots < 0) throw new ArgumentOutOfRangeException(nameof(freeSlots));
            if (offers == null) throw new ArgumentNullException(nameof(offers));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Pickup? best = null;
            foreach (var offer in offers)
            {
                if (string.IsNullOrWhiteSpace(offer.Id) || offer.Id.Trim() != offer.Id ||
                    !ids.Add(offer.Id))
                    throw new ArgumentException("Expected a unique, trimmed farm ID.", nameof(offers));
                if (offer.Pallets <= 0 || offer.NetGrams <= 0 || offer.DetourMeters < 0 ||
                    offer.Arrival < 0 || offer.Opens < 0 || offer.Closes <= offer.Opens ||
                    offer.LoadingMinutes <= 0)
                    throw new ArgumentOutOfRangeException(nameof(offers), offer.Id);

                long start = Math.Max(offer.Arrival, offer.Opens);
                // Compare remaining time before adding, even near long.MaxValue.
                if (offer.Pallets > freeSlots || offer.LoadingMinutes > offer.Closes - start)
                    continue;
                if (!best.HasValue || Better(offer, best.Value.Offer))
                    best = new Pickup(offer, start);
            }
            return (verdict, best);
        }

        static bool Better(Offer a, Offer b)
        {
            if (a.NetGrams != b.NetGrams) return a.NetGrams > b.NetGrams;
            if (a.DetourMeters != b.DetourMeters) return a.DetourMeters < b.DetourMeters;
            return string.CompareOrdinal(a.Id, b.Id) < 0;
        }
    }
}
