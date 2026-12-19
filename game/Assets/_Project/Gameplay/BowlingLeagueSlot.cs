using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BowlingLeagueSlot
    {
        public readonly struct Window
        {
            public readonly string Id;
            public readonly long Start, End;

            public Window(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        public enum Outcome { InvalidData, Unavailable, Scheduled }

        // Absolute simulation minutes [Start, End). A rejected cargo has no operation.
        public static (CargoFit.Verdict Verdict, Outcome? Status, (long Start, long End)? Slot)
            Find(CargoFit.Feature? declared, long arrival, long duration,
                IReadOnlyList<Window> hours, IReadOnlyList<Window> matches)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (arrival < 0 || duration <= 0 ||
                !TrySort(hours, ids, out var openings) || !TrySort(matches, ids, out var blocks))
                return (verdict, Outcome.InvalidData, null);

            int next = 0;
            long start = arrival;
            for (int i = 0; i < openings.Count; i++)
            {
                start = Math.Max(start, openings[i].Start);
                long close = openings[i].End;
                // Adjacent shifts keep the venue open continuously.
                while (i + 1 < openings.Count && openings[i + 1].Start <= close)
                    close = Math.Max(close, openings[++i].End);

                // A match spanning several shifts advances start past all of them.
                while (next < blocks.Count && blocks[next].Start < close)
                {
                    var match = blocks[next++];
                    if (duration <= match.Start - start)
                        return (verdict, Outcome.Scheduled, (start, start + duration));
                    start = Math.Max(start, match.End);
                }

                // Compare remaining minutes before adding, even at long.MaxValue.
                if (duration <= close - start)
                    return (verdict, Outcome.Scheduled, (start, start + duration));
            }
            return (verdict, Outcome.Unavailable, null);
        }

        private static bool TrySort(IReadOnlyList<Window> source, HashSet<string> ids,
            out List<Window> sorted)
        {
            sorted = new List<Window>();
            if (source == null) return false;
            foreach (var window in source)
            {
                if (string.IsNullOrWhiteSpace(window.Id) || !ids.Add(window.Id) ||
                    window.Start < 0 || window.End <= window.Start)
                    return false;
                sorted.Add(window);
            }
            sorted.Sort((a, b) => a.Start == b.Start
                ? string.CompareOrdinal(a.Id, b.Id)
                : a.Start.CompareTo(b.Start));
            return true;
        }
    }
}
