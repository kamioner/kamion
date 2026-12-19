using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CulletRecall
    {
        public readonly struct Share
        {
            public readonly string TripId;
            public readonly string BatchId;
            public readonly long Grams;

            public Share(string tripId, string batchId, long grams)
            {
                TripId = tripId;
                BatchId = batchId;
                Grams = grams;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<string> HeldTripIds { get; }
            public long ContaminatedGrams { get; }
            public long HeldGrams { get; }

            internal Result(List<string> trips, long contaminated, long held)
            {
                HeldTripIds = trips.AsReadOnly();
                ContaminatedGrams = contaminated;
                HeldGrams = held;
            }
        }

        // Brak dopasowania daje pusty raport. Brak zgodności pojazdu daje tylko werdykt.
        // Błędne dane zgłaszają ArgumentException, przekroczenie zakresu masy OverflowException.
        public static (CargoFit.Verdict Status, Result Report) Evaluate(
            CargoFit.Feature? declared, IEnumerable<Share> shares, IEnumerable<string> recalledBatchIds)
        {
            var status = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (shares == null) throw new ArgumentNullException(nameof(shares));
            if (recalledBatchIds == null) throw new ArgumentNullException(nameof(recalledBatchIds));

            var recalled = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in recalledBatchIds)
                if (string.IsNullOrWhiteSpace(id) || !recalled.Add(id))
                    throw new ArgumentException("Puste lub powtórzone ID partii.", nameof(recalledBatchIds));

            var pairs = new HashSet<(string Trip, string Batch)>();
            var totals = new Dictionary<string, (long Mass, long Contaminated)>(StringComparer.Ordinal);
            var order = new List<string>();
            foreach (var share in shares)
            {
                if (string.IsNullOrWhiteSpace(share.TripId) || string.IsNullOrWhiteSpace(share.BatchId))
                    throw new ArgumentException("Brak ID kursu lub partii.", nameof(shares));
                if (share.Grams <= 0)
                    throw new ArgumentOutOfRangeException(nameof(shares), "Masa udziału musi być dodatnia.");
                if (!pairs.Add((share.TripId, share.BatchId)))
                    throw new ArgumentException("Powtórzona para kurs–partia.", nameof(shares));

                if (!totals.TryGetValue(share.TripId, out var trip))
                    order.Add(share.TripId);
                checked
                {
                    trip.Mass += share.Grams;
                    if (recalled.Contains(share.BatchId)) trip.Contaminated += share.Grams;
                }
                totals[share.TripId] = trip;
            }

            // Kolejność wyznacza pierwszy udział kursu, również gdy był czysty.
            var heldTrips = new List<string>();
            long contaminated = 0, held = 0;
            foreach (var id in order)
            {
                var trip = totals[id];
                if (trip.Contaminated == 0) continue;
                heldTrips.Add(id);
                checked
                {
                    contaminated += trip.Contaminated;
                    held += trip.Mass;
                }
            }
            return (status, new Result(heldTrips, contaminated, held));
        }
    }
}
