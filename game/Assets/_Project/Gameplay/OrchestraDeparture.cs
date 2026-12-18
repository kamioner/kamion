using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraDeparture
    {
        public readonly struct Stop
        {
            public readonly string HallId;
            public readonly long TravelMinutes;
            public readonly long UnloadMinutes;
            public readonly long RehearsalMinute;

            public Stop(string hallId, long travelMinutes, long unloadMinutes, long rehearsalMinute)
            {
                HallId = hallId;
                TravelMinutes = travelMinutes;
                UnloadMinutes = unloadMinutes;
                RehearsalMinute = rehearsalMinute;
            }
        }

        public enum Outcome { NoPlan, InvalidData, Infeasible, Feasible }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Cargo;
            public readonly Outcome Status;
            public readonly long? LatestDepartureMinute;
            public readonly string LimitingHallId;

            internal Result(CargoFit.Verdict cargo, Outcome status, long? latest = null, string hall = null)
            {
                Cargo = cargo;
                Status = status;
                LatestDepartureMinute = latest;
                LimitingHallId = hall;
            }
        }

        // Times are nonnegative simulation minutes. Each leg starts at the base
        // or immediately after the previous unload, without waiting for rehearsal.
        public static Result Calculate(CargoFit.Feature? declared, long baseReadyMinute, IReadOnlyList<Stop> route)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (cargo != CargoFit.Verdict.Compatible)
                return new Result(cargo, Outcome.NoPlan);

            var invalid = new Result(cargo, Outcome.InvalidData);
            if (baseReadyMinute < 0 || route == null || route.Count == 0)
                return invalid;

            var halls = new HashSet<string>(StringComparer.Ordinal);
            long elapsed = 0;
            long latest = long.MaxValue;
            string limiting = null;
            foreach (var stop in route)
            {
                if (string.IsNullOrWhiteSpace(stop.HallId) || !halls.Add(stop.HallId) ||
                    stop.TravelMinutes < 0 || stop.UnloadMinutes < 0 || stop.RehearsalMinute < 0)
                    return invalid;

                if (stop.TravelMinutes > long.MaxValue - elapsed ||
                    stop.UnloadMinutes > long.MaxValue - elapsed - stop.TravelMinutes)
                    return invalid;

                elapsed += stop.TravelMinutes + stop.UnloadMinutes;
                // Backtrack from each deadline through the entire route prefix.
                long bound = stop.RehearsalMinute - elapsed;
                if (limiting == null || bound < latest ||
                    (bound == latest && string.CompareOrdinal(stop.HallId, limiting) < 0))
                {
                    latest = bound;
                    limiting = stop.HallId;
                }
            }

            return latest < baseReadyMinute
                ? new Result(cargo, Outcome.Infeasible)
                : new Result(cargo, Outcome.Feasible, latest, limiting);
        }
    }
}
