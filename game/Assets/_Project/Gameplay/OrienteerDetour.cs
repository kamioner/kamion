using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrienteerDetour
    {
        public enum Status { Blocked, Invalid, Infeasible, Scheduled }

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

        public readonly struct Gap
        {
            public readonly string Id;
            public readonly (long Meters, long Minutes) Direct, ToSupply, FromSupply;

            public Gap(string id, (long, long) direct, (long, long) toSupply, (long, long) fromSupply)
            {
                Id = id;
                Direct = direct;
                ToSupply = toSupply;
                FromSupply = fromSupply;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) &&
                Direct.Meters >= 0 && Direct.Minutes >= 0 &&
                ToSupply.Meters >= 0 && ToSupply.Minutes >= 0 &&
                FromSupply.Meters >= 0 && FromSupply.Minutes >= 0;
        }

        public sealed class Plan
        {
            public readonly string GapId;
            public readonly long ExtraMeters;
            public readonly IReadOnlyList<(string Id, long Arrival, long Start, long Finish)> Visits;

            internal Plan(Gap gap, long extra, (string, long, long, long)[] visits)
            {
                GapId = gap.Id;
                ExtraMeters = extra;
                Visits = Array.AsReadOnly(visits);
            }
        }

        // startMinute is arrival at stops[0]. Gap i connects stops[i] and stops[i+1].
        public static (CargoFit.Verdict Fit, Status State, Plan Result) Choose(
            CargoFit.Feature? declared, long startMinute, Stop[] stops, Gap[] gaps, Stop supply)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Status.Blocked, null);
            if (startMinute < 0 || stops == null || stops.Length < 2 ||
                gaps == null || gaps.Length != stops.Length - 1 || !supply.Valid)
                return (fit, Status.Invalid, null);

            var ids = new HashSet<string>(StringComparer.Ordinal) { supply.Id };
            foreach (var stop in stops)
                if (!stop.Valid || !ids.Add(stop.Id)) return (fit, Status.Invalid, null);
            ids.Clear();
            foreach (var gap in gaps)
                if (!gap.Valid || !ids.Add(gap.Id)) return (fit, Status.Invalid, null);

            try
            {
                long original = 0;
                foreach (var gap in gaps) original = checked(original + gap.Direct.Meters);

                var visits = new (string, long, long, long)[checked(stops.Length + 1)];
                Plan best = null;
                for (int i = 0; i < gaps.Length; i++)
                {
                    var gap = gaps[i];
                    long total = checked(original - gap.Direct.Meters +
                        gap.ToSupply.Meters + gap.FromSupply.Meters);
                    long extra = total - original;
                    long minute = startMinute;
                    int count = 0;
                    bool feasible = Visit(stops[0], 0);
                    for (int j = 0; feasible && j < gaps.Length; j++)
                    {
                        if (j == i)
                            feasible = Visit(supply, gap.ToSupply.Minutes) &&
                                Visit(stops[j + 1], gap.FromSupply.Minutes);
                        else
                            feasible = Visit(stops[j + 1], gaps[j].Direct.Minutes);
                    }

                    if (feasible && (best == null || extra < best.ExtraMeters ||
                        (extra == best.ExtraMeters && string.CompareOrdinal(gap.Id, best.GapId) < 0)))
                        best = new Plan(gap, extra, visits.AsSpan().ToArray());

                    bool Visit(Stop stop, long travel)
                    {
                        long arrival = checked(minute + travel);
                        long start = Math.Max(arrival, stop.Open);
                        minute = checked(start + stop.Service);
                        visits[count++] = (stop.Id, arrival, start, minute);
                        return start < stop.Close && minute <= stop.Close;
                    }
                }
                return (fit, best == null ? Status.Infeasible : Status.Scheduled, best);
            }
            catch (OverflowException)
            {
                return (fit, Status.Invalid, null);
            }
        }
    }
}
