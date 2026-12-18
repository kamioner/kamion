using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KayakLaunch
    {
        public readonly struct Window
        {
            public readonly long Start, End;
            public Window(long start, long end) => (Start, End) = (start, end);
        }

        public readonly struct Group
        {
            public readonly string Id;
            public readonly long Minutes;
            public Group(string id, long minutes) => (Id, Minutes) = (id, minutes);
        }

        public sealed class Plan
        {
            public IReadOnlyList<(string Id, Window Slot)> Launches { get; }
            public string FirstRefusedId { get; }

            internal Plan(List<(string, Window)> launches, string firstRefusedId)
            {
                Launches = launches.AsReadOnly();
                FirstRefusedId = firstRefusedId;
            }
        }

        // Queue order is FIFO. All windows use continuous simulation minutes [Start, End).
        // Only compatible cargo has a plan. Invalid scenario data throws before scheduling.
        public static (CargoFit.Verdict Status, Plan Schedule) Check(CargoFit.Feature? declared,
            IReadOnlyList<Window> opening, IReadOnlyList<Window> breaks, IReadOnlyList<Group> queue)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (queue == null) throw new ArgumentNullException(nameof(queue));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var group in queue)
            {
                if (string.IsNullOrWhiteSpace(group.Id) || !ids.Add(group.Id))
                    throw new ArgumentException("Expected unique nonblank group IDs.", nameof(queue));
                if (group.Minutes <= 0) throw new ArgumentOutOfRangeException(nameof(queue));
            }

            var hours = Union(opening, nameof(opening));
            var pauses = Union(breaks, nameof(breaks));
            var launches = new List<(string, Window)>();
            int next = 0;
            foreach (var gap in FreeWindows(hours, pauses))
            {
                long start = gap.Start;
                while (next < queue.Count)
                {
                    var group = queue[next];
                    // Compare remaining capacity first so even long.MaxValue cannot wrap.
                    if (group.Minutes > gap.End - start) break;
                    long end = start + group.Minutes;
                    launches.Add((group.Id, new Window(start, end)));
                    start = end;
                    next++;
                }
                if (next == queue.Count) break;
            }
            return (status, new Plan(launches, next < queue.Count ? queue[next].Id : null));
        }

        private static List<Window> Union(IReadOnlyList<Window> source, string parameter)
        {
            if (source == null) throw new ArgumentNullException(parameter);
            var sorted = new List<Window>(source);
            sorted.Sort((a, b) => a.Start != b.Start
                ? a.Start.CompareTo(b.Start) : a.End.CompareTo(b.End));
            var result = new List<Window>();
            Window previous = default;
            foreach (var w in sorted)
            {
                if (w.Start < 0 || w.End <= w.Start)
                    throw new ArgumentOutOfRangeException(parameter);
                if (w.Start == previous.Start && w.End == previous.End)
                    throw new ArgumentException("Duplicate window.", parameter);
                previous = w;

                int last = result.Count - 1;
                if (last < 0 || w.Start > result[last].End)
                    result.Add(w);
                else if (w.End > result[last].End)
                    result[last] = new Window(result[last].Start, w.End);
            }
            return result;
        }

        private static IEnumerable<Window> FreeWindows(List<Window> hours, List<Window> pauses)
        {
            int i = 0;
            foreach (var window in hours)
            {
                long start = window.Start;
                while (i < pauses.Count && pauses[i].Start < window.End)
                {
                    var pause = pauses[i];
                    if (start < pause.Start) yield return new Window(start, pause.Start);
                    start = Math.Max(start, pause.End);
                    if (start >= window.End) break; // Pause may also cover the next opening.
                    i++;
                }
                if (start < window.End) yield return new Window(start, window.End);
            }
        }
    }
}
