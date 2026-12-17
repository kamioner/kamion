using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferFallback
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoReplacement, Selected }

        public readonly struct Trip
        {
            public readonly string Id;
            public readonly string Destination;
            public readonly long Departure;
            public readonly long Arrival;
            public readonly int AvailablePallets;
            public readonly bool Cancelled;

            public Trip(string id, string destination, long departure, long arrival,
                int availablePallets, bool cancelled = false)
            {
                Id = id;
                Destination = destination;
                Departure = departure;
                Arrival = arrival;
                AvailablePallets = availablePallets;
                Cancelled = cancelled;
            }
        }

        // Simulation minutes from one epoch. Delta = actual arrival minus plan.
        // Each trip occupies [Departure, Arrival). Malformed rows invalidate the schedule.
        public static (Outcome Status, Trip? Replacement, long? DeltaMinutes) Select(
            CargoFit.Feature? declared, string destination, int pallets, long readyAt,
            long plannedArrival, IReadOnlyList<Trip> trips)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null);
            if (fit != CargoFit.Verdict.Compatible)
                return (Outcome.Unknown, null, null);

            if (string.IsNullOrWhiteSpace(destination) || pallets <= 0 ||
                readyAt < 0 || plannedArrival < 0 || trips == null)
                return (Outcome.InvalidInput, null, null);

            Trip? best = null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !ids.Add(trip.Id) ||
                    string.IsNullOrWhiteSpace(trip.Destination) || trip.AvailablePallets < 0 ||
                    trip.Departure < 0 || trip.Arrival <= trip.Departure)
                    return (Outcome.InvalidInput, null, null);

                if (trip.Cancelled || trip.Departure < readyAt || trip.AvailablePallets < pallets ||
                    !StringComparer.Ordinal.Equals(destination, trip.Destination))
                    continue;

                if (!best.HasValue || Precedes(trip, best.Value))
                    best = trip;
            }

            if (!best.HasValue)
                return (Outcome.NoReplacement, null, null);

            // Both operands are nonnegative longs, so even the extreme differences fit.
            return (Outcome.Selected, best, best.Value.Arrival - plannedArrival);
        }

        static bool Precedes(Trip candidate, Trip current)
        {
            if (candidate.Arrival != current.Arrival) return candidate.Arrival < current.Arrival;
            if (candidate.Departure != current.Departure) return candidate.Departure < current.Departure;
            return StringComparer.Ordinal.Compare(candidate.Id, current.Id) < 0;
        }
    }
}
