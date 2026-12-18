using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCrateWashSlot
    {
        public readonly struct Interval
        {
            public readonly string Id;
            public readonly long From, To;

            public Interval(string id, long from, long to)
            {
                Id = id;
                From = from;
                To = to;
            }
        }

        public readonly struct Slot
        {
            public readonly long Start, End, Cycles;

            internal Slot(long start, long end, long cycles)
            {
                Start = start;
                End = end;
                Cycles = cycles;
            }
        }

        public enum Status { CargoBlocked, InvalidData, NoSlot, Scheduled }

        // One washer. All times are simulation minutes, intervals are [From, To).
        public static (CargoFit.Verdict Fit, Status State, Slot? Booking) Find(
            CargoFit.Feature? declared, long arrival, long crates, long capacity,
            long setupMinutes, long cycleMinutes,
            IReadOnlyList<Interval> windows, IReadOnlyList<Interval> breaks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoBlocked, null);

            if (arrival < 0 || crates <= 0 || capacity <= 0 || setupMinutes < 0 || cycleMinutes <= 0)
                return (fit, Status.InvalidData, null);

            long cycles = 1 + (crates - 1) / capacity;
            if (cycles > (long.MaxValue - setupMinutes - arrival) / cycleMinutes)
                return (fit, Status.InvalidData, null);
            long duration = setupMinutes + cycles * cycleMinutes;

            var work = SortedCopy(windows);
            var pauses = SortedCopy(breaks);
            if (work == null || pauses == null)
                return (fit, Status.InvalidData, null);

            int p = 0;
            for (int i = 0; i < work.Count; i++)
            {
                long start = Math.Max(arrival, work[i].From);
                long limit = work[i].To;
                // Touching shifts provide continuous service.
                while (i + 1 < work.Count && work[i + 1].From <= limit)
                    limit = Math.Max(limit, work[++i].To);

                while (p < pauses.Count && pauses[p].From < limit)
                {
                    var pause = pauses[p];
                    if (pause.From - start >= duration)
                        break;
                    start = Math.Max(start, pause.To);
                    if (pause.To > limit)
                        break; // This pause may also cover the next shift.
                    p++;
                }

                if (limit - start >= duration)
                    return (fit, Status.Scheduled, new Slot(start, start + duration, cycles));
            }
            return (fit, Status.NoSlot, null);
        }

        private static List<Interval> SortedCopy(IReadOnlyList<Interval> source)
        {
            if (source == null) return null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var copy = new List<Interval>();
            foreach (var item in source)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Id.Trim() != item.Id ||
                    !ids.Add(item.Id) || item.From < 0 || item.To <= item.From)
                    return null;
                copy.Add(item);
            }
            copy.Sort((a, b) => a.From != b.From
                ? a.From.CompareTo(b.From)
                : string.CompareOrdinal(a.Id, b.Id));
            return copy;
        }
    }
}
