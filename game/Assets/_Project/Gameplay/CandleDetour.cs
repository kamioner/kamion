using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CandleDetour
    {
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long Opens, FinishBy, ServiceMinutes;

            public Stop(string id, long opens, long finishBy, long serviceMinutes)
            {
                Id = id;
                Opens = opens;
                FinishBy = finishBy;
                ServiceMinutes = serviceMinutes;
            }
        }

        public readonly struct Arc
        {
            public readonly string From, To;
            public readonly long Minutes;

            public Arc(string from, string to, long minutes)
            {
                From = from;
                To = to;
                Minutes = minutes;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, NoSolution, Found }

        public readonly struct Plan
        {
            // Number of original stops served before the extra stop.
            public readonly int Gap;
            public readonly long ReturnMinute;

            internal Plan(int gap, long returnMinute)
            {
                Gap = gap;
                ReturnMinute = returnMinute;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Outcome Status;
            public readonly Plan? Best;

            internal Result(CargoFit.Verdict verdict, Outcome status, Plan? best = null)
            {
                Verdict = verdict;
                Status = status;
                Best = best;
            }
        }

        // All times are continuous simulation minutes. Finish deadlines are inclusive.
        public static Result Evaluate(CargoFit.Feature? declared, string depot, long departure,
            IReadOnlyList<Stop> route, Stop extra, IReadOnlyList<Arc> arcs)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.NotEvaluated);

            var invalid = new Result(verdict, Outcome.InvalidData);
            if (string.IsNullOrWhiteSpace(depot) || departure < 0 || route == null ||
                route.Count == int.MaxValue || arcs == null)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal) { depot };
            bool Register(Stop stop) =>
                !string.IsNullOrWhiteSpace(stop.Id) && ids.Add(stop.Id) &&
                stop.Opens >= 0 && stop.FinishBy >= stop.Opens && stop.ServiceMinutes >= 0;

            if (!Register(extra)) return invalid;
            foreach (var stop in route)
                if (!Register(stop)) return invalid;

            var travel = new Dictionary<(string, string), long>();
            foreach (var arc in arcs)
            {
                if (!ids.Contains(arc.From) || !ids.Contains(arc.To) || arc.Minutes < 0 ||
                    !travel.TryAdd((arc.From, arc.To), arc.Minutes))
                    return invalid;
            }

            Plan? best = null;
            try
            {
                for (int gap = 0; gap <= route.Count; gap++)
                {
                    long? back = Simulate(depot, departure, route, extra, travel, gap);
                    if (back.HasValue && (!best.HasValue || back.Value < best.Value.ReturnMinute))
                        best = new Plan(gap, back.Value);
                }
            }
            catch (OverflowException)
            {
                return invalid;
            }
            return new Result(verdict, best.HasValue ? Outcome.Found : Outcome.NoSolution, best);
        }

        private static long? Simulate(string depot, long minute, IReadOnlyList<Stop> route,
            Stop extra, Dictionary<(string, string), long> travel, int gap)
        {
            string from = depot;
            for (int i = 0; i <= route.Count; i++)
            {
                Stop next = i == gap ? extra : route[i < gap ? i : i - 1];
                if (!travel.TryGetValue((from, next.Id), out long drive)) return null;
                long arrival = checked(minute + drive);
                minute = checked(Math.Max(arrival, next.Opens) + next.ServiceMinutes);
                if (minute > next.FinishBy) return null;
                from = next.Id;
            }

            if (!travel.TryGetValue((from, depot), out long back)) return null;
            return checked(minute + back);
        }
    }
}
