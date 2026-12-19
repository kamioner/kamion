using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-8309. All times are whole simulation minutes on one continuous timeline.
    public static class ArchiveUrgentBox
    {
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long Open, Close, Service;

            public Stop(string id, long open, long close, long service)
            {
                Id = id;
                Open = open;
                Close = close;
                Service = service;
            }
        }

        public readonly struct Leg
        {
            public readonly string From, To;
            public readonly long Minutes;

            public Leg(string from, string to, long minutes)
            {
                From = from;
                To = to;
                Minutes = minutes;
            }
        }

        public readonly struct Visit
        {
            public readonly string Id;
            public readonly long Arrival, Start, End;
            public long Waiting => Start - Arrival;

            internal Visit(string id, long arrival, long start, long end)
            {
                Id = id;
                Arrival = arrival;
                Start = start;
                End = end;
            }
        }

        public sealed class Plan
        {
            // Gap is the zero-based index of the fixed stop preceding pickup.
            public readonly int Gap;
            public readonly long ExtraDriving;
            public readonly IReadOnlyList<Visit> Visits;

            internal Plan(int gap, long extraDriving, Visit[] visits)
            {
                Gap = gap;
                ExtraDriving = extraDriving;
                Visits = Array.AsReadOnly(visits);
            }
        }

        public enum Outcome { InvalidData, Infeasible, Scheduled }

        // Supply each original leg and both directed replacement legs for every gap.
        // Arrival at the first stop includes no service. Delivery adds time at the last stop.
        public static (CargoFit.Verdict Fit, Outcome? Status, Plan Schedule) Evaluate(
            CargoFit.Feature? declared, long firstArrival, IReadOnlyList<Stop> route,
            Stop pickup, long deliveryService, IReadOnlyList<Leg> legs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);

            var invalid = (fit, (Outcome?)Outcome.InvalidData, (Plan)null);
            if (firstArrival < 0 || deliveryService < 0 || route == null ||
                route.Count < 2 || route.Count == int.MaxValue || legs == null)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool Register(Stop s) => !string.IsNullOrWhiteSpace(s.Id) && ids.Add(s.Id) &&
                s.Open >= 0 && s.Open < s.Close && s.Service >= 0;

            if (!Register(pickup)) return invalid;
            foreach (var stop in route)
                if (!Register(stop)) return invalid;

            var travel = new Dictionary<(string, string), long>();
            foreach (var leg in legs)
            {
                if (!ids.Contains(leg.From) || !ids.Contains(leg.To) || leg.From == leg.To ||
                    leg.Minutes < 0 || !travel.TryAdd((leg.From, leg.To), leg.Minutes))
                    return invalid;
            }

            try
            {
                long baseline = 0;
                for (int i = 0; i < route.Count - 1; i++)
                {
                    string from = route[i].Id, to = route[i + 1].Id;
                    if (!travel.TryGetValue((from, to), out long direct) ||
                        !travel.ContainsKey((from, pickup.Id)) ||
                        !travel.ContainsKey((pickup.Id, to))) return invalid;
                    baseline = checked(baseline + direct);
                }

                long finalService = checked(route[route.Count - 1].Service + deliveryService);
                var visits = new Visit[route.Count + 1];
                Plan best = null;
                for (int gap = 0; gap < route.Count - 1; gap++)
                {
                    string from = route[gap].Id, to = route[gap + 1].Id;
                    long driving = checked(baseline - travel[(from, to)] +
                        travel[(from, pickup.Id)] + travel[(pickup.Id, to)]);
                    if (!Simulate(gap)) continue;

                    // Ascending gaps retain the first equal detour.
                    long extra = driving - baseline;
                    if (best == null || extra < best.ExtraDriving)
                        best = new Plan(gap, extra, (Visit[])visits.Clone());
                }
                return (fit, best == null ? Outcome.Infeasible : Outcome.Scheduled, best);

                bool Simulate(int gap)
                {
                    long time = firstArrival;
                    for (int i = 0; i < visits.Length; i++)
                    {
                        Stop stop = i == gap + 1 ? pickup : route[i <= gap ? i : i - 1];
                        if (i > 0) time = checked(time + travel[(visits[i - 1].Id, stop.Id)]);
                        long start = Math.Max(time, stop.Open);
                        if (start >= stop.Close) return false;
                        long service = i == route.Count ? finalService : stop.Service;
                        long end = checked(start + service);
                        if (end > stop.Close) return false;
                        visits[i] = new Visit(stop.Id, time, start, end);
                        time = end;
                    }
                    return true;
                }
            }
            catch (OverflowException)
            {
                return invalid;
            }
        }
    }
}
