using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryMist
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Selected }

        // All timestamps are simulation minutes from the same epoch.
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long Arrival, Opens, Closes, ServiceMinutes;

            public Stop(string id, long arrival, long opens, long closes, long serviceMinutes)
            {
                Id = id;
                Arrival = arrival;
                Opens = opens;
                Closes = closes;
                ServiceMinutes = serviceMinutes;
            }
        }

        // Latest route arrival wins, independent of input order and waiting time.
        public static (Status Outcome, string StopId, long? Start, long? Finish) Select(
            CargoFit.Feature? declared, long lastMist, long maxGapMinutes, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null, null);

            if (stops == null || lastMist < 0 || maxGapMinutes <= 0 ||
                lastMist > long.MaxValue - maxGapMinutes)
                return (Status.InvalidInput, null, null, null);

            long deadline = lastMist + maxGapMinutes;
            long latestArrival = -1;
            (Status Outcome, string StopId, long? Start, long? Finish) best =
                (Status.NoSolution, null, null, null);

            foreach (var stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || stop.Arrival < lastMist ||
                    stop.Opens < 0 || stop.Closes <= stop.Opens || stop.ServiceMinutes <= 0)
                    return (Status.InvalidInput, null, null, null);

                long start = Math.Max(stop.Arrival, stop.Opens);
                if (start > long.MaxValue - stop.ServiceMinutes)
                    return (Status.InvalidInput, null, null, null);

                // [start, finish) may end exactly at closing or at the deadline.
                long finish = start + stop.ServiceMinutes;
                if (finish > deadline || finish > stop.Closes)
                    continue;

                if (stop.Arrival > latestArrival ||
                    (stop.Arrival == latestArrival && string.CompareOrdinal(stop.Id, best.StopId) < 0))
                {
                    latestArrival = stop.Arrival;
                    best = (Status.Selected, stop.Id, start, finish);
                }
            }

            return best;
        }
    }
}
