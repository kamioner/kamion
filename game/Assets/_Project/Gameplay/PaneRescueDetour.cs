using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescueDetour
    {
        public enum Outcome { CargoBlocked, InvalidData, NoSolution, Scheduled }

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

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) &&
                Open >= 0 && Close > Open && Service >= 0;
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

        // Continuous simulation minutes. Plan IDs identify events, including distinct
        // departure and return events at the same depot. Gap 0 follows plan[0].
        // Departure is already serviced. Its window constrains the fixed finish.
        public static (CargoFit.Verdict Cargo, Outcome Status, int? Gap, long? ReturnMinute)
            Choose(CargoFit.Feature? declared, long departure, IReadOnlyList<Stop> plan,
                Stop repair, IReadOnlyList<Leg> legs)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (cargo != CargoFit.Verdict.Compatible)
                return (cargo, Outcome.CargoBlocked, null, null);

            var invalid = (cargo, Outcome.InvalidData, (int?)null, (long?)null);
            if (plan == null || plan.Count < 2 || legs == null || departure < 0 || !repair.Valid)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal) { repair.Id };
            foreach (var stop in plan)
                if (!stop.Valid || !ids.Add(stop.Id))
                    return invalid;

            var travel = new Dictionary<(string, string), long>();
            foreach (var leg in legs)
                if (!ids.Contains(leg.From) || !ids.Contains(leg.To) || leg.Minutes < 0 ||
                    !travel.TryAdd((leg.From, leg.To), leg.Minutes))
                    return invalid;

            var start = plan[0];
            long begin = departure - start.Service;
            if (begin < start.Open || begin >= start.Close || departure > start.Close)
                return (cargo, Outcome.NoSolution, null, null);

            int? bestGap = null;
            long? bestReturn = null;
            try
            {
                // Strict improvement preserves the earliest gap on equal returns.
                for (int gap = 0; gap < plan.Count - 1; gap++)
                {
                    long time = departure;
                    string previous = start.Id;
                    bool feasible = true;
                    for (int i = 1; i < plan.Count; i++)
                    {
                        if ((i - 1 == gap && !Visit(repair)) || !Visit(plan[i]))
                        {
                            feasible = false;
                            break;
                        }
                    }

                    if (feasible && (!bestReturn.HasValue || time < bestReturn.Value))
                    {
                        bestReturn = time;
                        bestGap = gap;
                    }

                    bool Visit(Stop stop)
                    {
                        if (!travel.TryGetValue((previous, stop.Id), out long duration))
                            return false;

                        long serviceStart = Math.Max(stop.Open, checked(time + duration));
                        if (serviceStart >= stop.Close)
                            return false;
                        time = checked(serviceStart + stop.Service);
                        previous = stop.Id;
                        return time <= stop.Close;
                    }
                }
            }
            catch (OverflowException)
            {
                return invalid;
            }

            return (cargo, bestGap.HasValue ? Outcome.Scheduled : Outcome.NoSolution,
                bestGap, bestReturn);
        }
    }
}
