using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescueDryDock
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long Minutes;

            public Crate(string id, long minutes)
            {
                Id = id;
                Minutes = minutes;
            }
        }

        public readonly struct Rain
        {
            public readonly string Id;
            public readonly long From;
            public readonly long To;

            public Rain(string id, long from, long to)
            {
                Id = id;
                From = from;
                To = to;
            }
        }

        public sealed class Schedule
        {
            public IReadOnlyList<(string Id, long Start)> Starts { get; }
            public IReadOnlyList<Crate> Remaining { get; }

            internal Schedule(List<(string Id, long Start)> starts, List<Crate> remaining)
            {
                Starts = starts.AsReadOnly();
                Remaining = remaining.AsReadOnly();
            }
        }

        // Absolute simulation minutes, [from, to). Invalid data throws after the pallet check.
        // A valid but fully blocked window yields a schedule with the entire queue remaining.
        public static (CargoFit.Verdict Verdict, Schedule Result) Plan(
            CargoFit.Feature? declared, long from, long to,
            IReadOnlyList<Crate> queue, IReadOnlyList<Rain> rain)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (from < 0 || to <= from) throw new ArgumentOutOfRangeException(nameof(from));
            if (queue == null) throw new ArgumentNullException(nameof(queue));
            if (rain == null) throw new ArgumentNullException(nameof(rain));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var crate in queue)
            {
                CheckId(crate.Id, ids, nameof(queue));
                if (crate.Minutes <= 0) throw new ArgumentOutOfRangeException(nameof(queue));
            }

            ids.Clear();
            var showers = new List<Rain>(rain.Count);
            foreach (var shower in rain)
            {
                CheckId(shower.Id, ids, nameof(rain));
                if (shower.From < 0 || shower.To <= shower.From)
                    throw new ArgumentOutOfRangeException(nameof(rain));
                if (shower.To > from && shower.From < to) showers.Add(shower);
            }
            showers.Sort((a, b) => a.From != b.From
                ? a.From.CompareTo(b.From) : string.CompareOrdinal(a.Id, b.Id));

            var starts = new List<(string Id, long Start)>();
            long cursor = from;
            void FillUntil(long end)
            {
                while (starts.Count < queue.Count)
                {
                    var crate = queue[starts.Count];
                    // Compare before adding so even long.MaxValue cannot wrap.
                    if (crate.Minutes > end - cursor) break;
                    starts.Add((crate.Id, cursor));
                    cursor += crate.Minutes;
                }
            }

            foreach (var shower in showers)
            {
                if (cursor < shower.From) FillUntil(shower.From);
                // Overlapping showers extend the same blocked interval.
                cursor = Math.Max(cursor, shower.To);
                if (cursor >= to) break;
            }
            if (cursor < to) FillUntil(to);

            var remaining = new List<Crate>(queue.Count - starts.Count);
            for (int i = starts.Count; i < queue.Count; i++) remaining.Add(queue[i]);
            return (verdict, new Schedule(starts, remaining));
        }

        private static void CheckId(string id, HashSet<string> ids, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !ids.Add(id))
                throw new ArgumentException("Expected a unique, nonblank ID without outer whitespace.", parameter);
        }
    }
}
