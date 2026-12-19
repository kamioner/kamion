using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragDryPickup
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, Ready }

        // Absolute simulation minutes. Each batch dries independently.
        public static (CargoFit.Verdict Fit, Outcome Status,
            IReadOnlyList<(string Id, long ReadyAt)> Schedule, IReadOnlyList<string> Pickup)
            Plan(CargoFit.Feature? declared, long arrival,
                IReadOnlyList<(string Id, long WashEnd, long Work)> batches,
                IReadOnlyList<(long Start, long End)> outages)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null, null);
            if (arrival < 0 || batches == null || batches.Count == 0 || outages == null)
                return (fit, Outcome.InvalidData, null, null);

            var stops = new List<(long Start, long End)>(outages);
            foreach (var stop in stops)
                if (stop.Start < 0 || stop.End <= stop.Start)
                    return (fit, Outcome.InvalidData, null, null);
            stops.Sort((a, b) => a.Start.CompareTo(b.Start));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var schedule = new List<(string Id, long ReadyAt)>();
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    batch.WashEnd < 0 || batch.Work <= 0)
                    return (fit, Outcome.InvalidData, null, null);

                long cursor = batch.WashEnd;
                long remaining = batch.Work;
                foreach (var stop in stops)
                {
                    if (stop.End <= cursor) continue;
                    // Count only working time before the next uncovered part of a stop.
                    long gap = Math.Max(0L, stop.Start - cursor);
                    if (remaining <= gap) break;
                    remaining -= gap;
                    cursor = stop.End;
                }
                if (remaining > long.MaxValue - cursor)
                    return (fit, Outcome.InvalidData, null, null);
                schedule.Add((batch.Id, cursor + remaining));
            }

            schedule.Sort((a, b) => a.ReadyAt != b.ReadyAt
                ? a.ReadyAt.CompareTo(b.ReadyAt) : string.CompareOrdinal(a.Id, b.Id));
            var pickup = new List<string>();
            foreach (var item in schedule)
                if (item.ReadyAt <= arrival) pickup.Add(item.Id);
            return (fit, pickup.Count == 0 ? Outcome.Infeasible : Outcome.Ready, schedule, pickup);
        }
    }
}
