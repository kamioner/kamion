using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShuttleHallRelay
    {
        public enum Outcome { Infeasible, Selected }

        public readonly struct Trip
        {
            public readonly string Id;
            public readonly long DepartMinute, ArriveMinute;

            public Trip(string id, long departMinute, long arriveMinute)
            {
                Id = id;
                DepartMinute = departMinute;
                ArriveMinute = arriveMinute;
            }
        }

        public readonly struct Choice
        {
            public readonly string TripId;
            public readonly long DepartMinute, ArriveMinute, LoadedAt, ReadyAt, SpareMinutes;

            internal Choice(Trip trip, long loadedAt, long readyAt, long spareMinutes)
            {
                TripId = trip.Id;
                DepartMinute = trip.DepartMinute;
                ArriveMinute = trip.ArriveMinute;
                LoadedAt = loadedAt;
                ReadyAt = readyAt;
                SpareMinutes = spareMinutes;
            }
        }

        // Scheduled shuttle between halls. Loading occupies [release, loadedAt).
        // Departure at loadedAt is allowed. Setup occupies [arrival, readyAt).
        // Ready exactly at the final start yields zero spare minutes.
        // Invalid data throws. A compatible call with no usable trip is Infeasible.
        public static (CargoFit.Verdict Status, Outcome? Result, Choice? Selected) Choose(
            CargoFit.Feature? declared, long releaseMinute, long loadMinutes,
            long setupMinutes, long finalMinute, IReadOnlyList<Trip> trips)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null, null);

            if (releaseMinute < 0) throw new ArgumentOutOfRangeException(nameof(releaseMinute));
            if (loadMinutes < 0) throw new ArgumentOutOfRangeException(nameof(loadMinutes));
            if (setupMinutes < 0) throw new ArgumentOutOfRangeException(nameof(setupMinutes));
            if (finalMinute < 0) throw new ArgumentOutOfRangeException(nameof(finalMinute));
            if (trips == null) throw new ArgumentNullException(nameof(trips));

            long loadedAt = checked(releaseMinute + loadMinutes);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Choice? best = null;

            foreach (var trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !ids.Add(trip.Id))
                    throw new ArgumentException("Expected unique nonblank trip IDs.", nameof(trips));
                if (trip.DepartMinute < 0 || trip.ArriveMinute <= trip.DepartMinute)
                    throw new ArgumentException("Invalid trip window for " + trip.Id, nameof(trips));

                long readyAt = checked(trip.ArriveMinute + setupMinutes);
                // Missed loading window or setup finishing after the final start.
                if (trip.DepartMinute < loadedAt || readyAt > finalMinute)
                    continue;

                long spare = finalMinute - readyAt;
                if (!best.HasValue || trip.ArriveMinute < best.Value.ArriveMinute ||
                    (trip.ArriveMinute == best.Value.ArriveMinute &&
                     string.CompareOrdinal(trip.Id, best.Value.TripId) < 0))
                    best = new Choice(trip, loadedAt, readyAt, spare);
            }

            return best.HasValue
                ? (status, Outcome.Selected, best)
                : (status, Outcome.Infeasible, null);
        }
    }
}
