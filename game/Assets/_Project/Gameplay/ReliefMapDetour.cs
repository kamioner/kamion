using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapDetour
    {
        public enum Outcome { Blocked, Invalid, Infeasible, Success }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long ServiceMinutes;
            public readonly long FinishBy;

            public Stop(string id, long serviceMinutes, long finishBy)
            {
                Id = id;
                ServiceMinutes = serviceMinutes;
                FinishBy = finishBy;
            }
        }

        // Absolute simulation minutes. Route includes both depot visits.
        // Index is the pickup position in the expanded route (1 = after departure).
        public static (CargoFit.Verdict Fit, Outcome Status, int Index, long ReturnMinute) Find(
            CargoFit.Feature? declared, long start, IReadOnlyList<Stop> route, Stop pickup,
            IReadOnlyList<(string From, string To, long Minutes)> legs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, -1, -1);

            var invalid = (fit, Outcome.Invalid, -1, -1L);
            if (start < 0 || route == null || route.Count < 2 || legs == null || !Valid(pickup))
                return invalid;

            int last = route.Count - 1;
            var ids = new HashSet<string>(StringComparer.Ordinal) { pickup.Id };
            for (int i = 0; i <= last; i++)
            {
                if (!Valid(route[i]) || (i < last && !ids.Add(route[i].Id)))
                    return invalid;
            }
            if (route[0].Id != route[last].Id) return invalid;

            var travel = new Dictionary<(string, string), long>();
            foreach (var leg in legs)
            {
                var key = (leg.From, leg.To);
                if (!ids.Contains(leg.From) || !ids.Contains(leg.To) ||
                    leg.Minutes < 0 || travel.ContainsKey(key))
                    return invalid;
                travel.Add(key, leg.Minutes);
            }

            try
            {
                checked
                {
                    // Without waiting, an arrival shifts every later completion equally.
                    var duration = new long[route.Count];
                    var latestArrival = new long[route.Count];
                    for (int i = last; i >= 1; i--)
                    {
                        Stop stop = route[i];
                        long tail = 0;
                        if (i < last)
                        {
                            if (!travel.TryGetValue((stop.Id, route[i + 1].Id), out long drive))
                                return invalid;
                            tail = drive + duration[i + 1];
                        }
                        duration[i] = stop.ServiceMinutes + tail;
                        latestArrival[i] = stop.FinishBy - stop.ServiceMinutes;
                        if (i < last)
                            latestArrival[i] = Math.Min(latestArrival[i],
                                latestArrival[i + 1] - travel[(stop.Id, route[i + 1].Id)] - stop.ServiceMinutes);
                    }

                    long finish = start + route[0].ServiceMinutes;
                    bool prefixOk = finish <= route[0].FinishBy;
                    int best = -1;
                    long earliest = -1;
                    for (int i = 1; i <= last; i++)
                    {
                        string from = route[i - 1].Id, to = route[i].Id;
                        if (!travel.TryGetValue((from, pickup.Id), out long inbound) ||
                            !travel.TryGetValue((pickup.Id, to), out long outbound))
                            return invalid;

                        long collected = finish + inbound + pickup.ServiceMinutes;
                        long arrival = collected + outbound;
                        long result = arrival + duration[i];
                        if (prefixOk && collected <= pickup.FinishBy && arrival <= latestArrival[i] &&
                            (best < 0 || result < earliest))
                        {
                            best = i;
                            earliest = result;
                        }

                        if (i == last) break;
                        if (!travel.TryGetValue((from, to), out long direct)) return invalid;
                        finish += direct + route[i].ServiceMinutes;
                        prefixOk &= finish <= route[i].FinishBy;
                    }
                    return (fit, best < 0 ? Outcome.Infeasible : Outcome.Success, best, earliest);
                }
            }
            catch (OverflowException)
            {
                return invalid;
            }
        }

        private static bool Valid(Stop stop) =>
            !string.IsNullOrWhiteSpace(stop.Id) && stop.ServiceMinutes >= 0 && stop.FinishBy >= 0;
    }
}
