using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragHallDock
    {
        public enum Outcome { CargoRejected, InvalidData, NoSlot, Scheduled }

        // Absolute simulation minutes, [Start, End). IDs are unique across the scenario.
        public readonly struct Interval
        {
            public readonly string Id;
            public readonly long Start, End;

            public Interval(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        public readonly struct Plan
        {
            public readonly long Start, End, Wait;

            internal Plan(long start, long duration, long arrival)
            {
                Start = start;
                End = checked(start + duration);
                Wait = start - arrival;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, Plan? Unloading) Find(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Interval> windows, IReadOnlyList<Interval> blocks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoRejected, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (arrival < 0 || duration <= 0 || duration > long.MaxValue - arrival ||
                !TryMerge(windows, ids, out var open) || !TryMerge(blocks, ids, out var busy))
                return (fit, Outcome.InvalidData, null);

            int index = 0;
            foreach (var window in open)
            {
                long start = Math.Max(arrival, window.Start);
                if (start >= window.End) continue;

                while (index < busy.Count && busy[index].Start < window.End)
                {
                    var block = busy[index];
                    if (block.Start - start >= duration)
                        return (fit, Outcome.Scheduled, new Plan(start, duration, arrival));

                    start = Math.Max(start, block.End);
                    // A long block may also cover the next reception window.
                    if (start >= window.End) break;
                    index++;
                }

                if (window.End - start >= duration)
                    return (fit, Outcome.Scheduled, new Plan(start, duration, arrival));
            }
            return (fit, Outcome.NoSlot, null);
        }

        private static bool TryMerge(IReadOnlyList<Interval> source, HashSet<string> ids,
            out List<Interval> merged)
        {
            merged = new List<Interval>();
            if (source == null) return false;
            var sorted = new List<Interval>(source.Count);
            foreach (var item in source)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                    item.Start < 0 || item.End <= item.Start) return false;
                sorted.Add(item);
            }
            sorted.Sort((a, b) => a.Start != b.Start
                ? a.Start.CompareTo(b.Start) : string.CompareOrdinal(a.Id, b.Id));

            foreach (var item in sorted)
            {
                int last = merged.Count - 1;
                if (last < 0 || item.Start > merged[last].End)
                    merged.Add(item);
                else if (item.End > merged[last].End)
                    merged[last] = new Interval(merged[last].Id, merged[last].Start, item.End);
            }
            return true;
        }
    }
}
