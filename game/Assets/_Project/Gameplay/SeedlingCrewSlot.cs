using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SeedlingCrewSlot
    {
        public readonly struct Window
        {
            public readonly long From, To;
            public Window(long from, long to) { From = from; To = to; }
        }

        public readonly struct Crew
        {
            public readonly string Id;
            public readonly IReadOnlyList<Window> Shifts;
            public Crew(string id, IReadOnlyList<Window> shifts) { Id = id; Shifts = shifts; }
        }

        public readonly struct Slot
        {
            public readonly string CrewId;
            public readonly long Start, End, WaitMinutes;

            internal Slot(string id, long start, long duration, long arrival)
            {
                CrewId = id;
                Start = start;
                End = checked(start + duration);
                WaitMinutes = start - arrival;
            }
        }

        public enum Outcome { InvalidData, Unavailable, Found }

        // All times are absolute simulation minutes. A rejected load has no scheduling outcome.
        public static (CargoFit.Verdict Fit, Outcome? Status, Slot? Booking) Find(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Window> openings, IReadOnlyList<Crew> crews)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (arrival < 0 || duration <= 0 || arrival > long.MaxValue - duration ||
                crews == null || !TryMerge(openings, out var hours))
                return (fit, Outcome.InvalidData, null);

            // Only keep openings long enough for an entire unloading.
            hours.RemoveAll(w => w.To - w.From < duration);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Slot? best = null;
            foreach (var crew in crews)
            {
                if (string.IsNullOrWhiteSpace(crew.Id) || !ids.Add(crew.Id) ||
                    !TryMerge(crew.Shifts, out var shifts))
                    return (fit, Outcome.InvalidData, null);

                foreach (var shift in shifts)
                {
                    long ready = Math.Max(arrival, shift.From);
                    if (shift.To - ready < duration) continue;

                    // First opening whose end leaves enough time from ready.
                    int lo = 0, hi = hours.Count;
                    while (lo < hi)
                    {
                        int mid = lo + (hi - lo) / 2;
                        if (hours[mid].To - ready < duration) lo = mid + 1;
                        else hi = mid;
                    }
                    if (lo == hours.Count) break;
                    long start = Math.Max(ready, hours[lo].From);
                    if (shift.To - start < duration) continue;
                    if (!best.HasValue || start < best.Value.Start ||
                        (start == best.Value.Start && string.CompareOrdinal(crew.Id, best.Value.CrewId) < 0))
                        best = new Slot(crew.Id, start, duration, arrival);
                    break;
                }
            }
            return (fit, best.HasValue ? Outcome.Found : Outcome.Unavailable, best);
        }

        private static bool TryMerge(IReadOnlyList<Window> source, out List<Window> merged)
        {
            merged = new List<Window>();
            if (source == null) return false;
            var sorted = new List<Window>(source);
            sorted.Sort((a, b) => a.From != b.From ? a.From.CompareTo(b.From) : a.To.CompareTo(b.To));
            Window? previous = null;
            foreach (var w in sorted)
            {
                if (w.From < 0 || w.To <= w.From ||
                    (previous.HasValue && previous.Value.From == w.From && previous.Value.To == w.To))
                    return false;
                previous = w;
                int last = merged.Count - 1;
                if (last < 0 || w.From > merged[last].To) merged.Add(w);
                else merged[last] = new Window(merged[last].From, Math.Max(merged[last].To, w.To));
            }
            return true;
        }
    }
}
