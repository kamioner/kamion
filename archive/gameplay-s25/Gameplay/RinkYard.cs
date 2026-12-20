using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RinkYard
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSlot, Planned }

        // Half-open intervals in absolute simulation minutes.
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
            public readonly long EntryStart, UnloadStart, ExitStart, Departure;

            internal Plan(long start, long entry, long unload, long exit)
            {
                EntryStart = start;
                UnloadStart = checked(start + entry);
                ExitStart = checked(UnloadStart + unload);
                Departure = checked(ExitStart + exit);
            }
        }

        public static (Status Status, Plan? Visit) Schedule(
            CargoFit.Feature? declared, long arrival, long entry, long unload, long exit,
            IReadOnlyList<Interval> windows, IReadOnlyList<Interval> blocks)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (verdict == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (arrival < 0 || entry <= 0 || unload <= 0 || exit <= 0 ||
                long.MaxValue - arrival - entry < unload ||
                long.MaxValue - arrival - entry - unload < exit)
                return (Status.InvalidData, null);

            var open = Union(windows);
            var busy = Union(blocks);
            if (open == null || busy == null) return (Status.InvalidData, null);

            long duration = entry + unload + exit;
            int next = 0;
            foreach (var window in open)
            {
                long start = Math.Max(arrival, window.Start);
                // Keep a block spanning several windows until its end is behind us.
                while (next < busy.Count && busy[next].Start < window.End)
                {
                    var block = busy[next];
                    if (block.Start - start >= duration)
                        return (Status.Planned, new Plan(start, entry, unload, exit));

                    start = Math.Max(start, block.End);
                    if (start >= window.End) break;
                    next++;
                }

                if (window.End - start >= duration)
                    return (Status.Planned, new Plan(start, entry, unload, exit));
            }
            return (Status.NoSlot, null);
        }

        // IDs are unique within each calendar. Sort a copy and join touching ranges.
        private static List<Interval> Union(IReadOnlyList<Interval> source)
        {
            if (source == null) return null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sorted = new List<Interval>(source.Count);
            foreach (var item in source)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                    item.Start < 0 || item.End <= item.Start)
                    return null;
                sorted.Add(item);
            }

            sorted.Sort((a, b) => a.Start != b.Start
                ? a.Start.CompareTo(b.Start) : string.CompareOrdinal(a.Id, b.Id));
            var merged = new List<Interval>();
            foreach (var item in sorted)
            {
                int last = merged.Count - 1;
                if (last < 0 || item.Start > merged[last].End)
                    merged.Add(item);
                else if (item.End > merged[last].End)
                    merged[last] = new Interval(merged[last].Id, merged[last].Start, item.End);
            }
            return merged;
        }
    }
}
