using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CurlingDockWindow
    {
        public enum Outcome { CargoBlocked, InvalidData, Infeasible, Selected }

        public readonly struct Trip
        {
            public string Id { get; }
            public long ArrivalMinute { get; }

            public Trip(string id, long arrivalMinute)
            {
                Id = id;
                ArrivalMinute = arrivalMinute;
            }
        }

        // All times are continuous simulation minutes. Both activities take positive time.
        public static (CargoFit.Verdict Fit, Outcome Status, (Trip Trip, long SpareMinutes)? Selection)
            Select(CargoFit.Feature? declared, IReadOnlyList<Trip> trips, long releaseMinute,
                long matchMinute, long unloadMinutes, long acclimationMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);

            if (trips == null || releaseMinute < 0 || matchMinute < 0 ||
                unloadMinutes <= 0 || acclimationMinutes <= 0)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Trip? best = null;
            foreach (var trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !ids.Add(trip.Id) || trip.ArrivalMinute < 0)
                    return (fit, Outcome.InvalidData, null);

                if (trip.ArrivalMinute < releaseMinute)
                    continue;

                if (!best.HasValue || trip.ArrivalMinute < best.Value.ArrivalMinute ||
                    (trip.ArrivalMinute == best.Value.ArrivalMinute &&
                     string.CompareOrdinal(trip.Id, best.Value.Id) < 0))
                    best = trip;
            }

            // Durations are shared, so no later arrival can improve the margin.
            // Subtract in stages to avoid overflowing even at long.MaxValue.
            if (!best.HasValue)
                return (fit, Outcome.Infeasible, null);

            long remaining = matchMinute - best.Value.ArrivalMinute;
            if (remaining < unloadMinutes || remaining - unloadMinutes < acclimationMinutes)
                return (fit, Outcome.Infeasible, null);

            return (fit, Outcome.Selected, (best.Value, remaining - unloadMinutes - acclimationMinutes));
        }
    }
}
