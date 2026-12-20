using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryDockSlot
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, Infeasible, Found }

        // Absolute simulation minutes, [FromMinute, ToMinute), without midnight wrap.
        public readonly struct Interval
        {
            public readonly long FromMinute, ToMinute;

            public Interval(long fromMinute, long toMinute)
            {
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }
        }

        public sealed class Dock
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> PalletIds;
            public readonly IReadOnlyList<Interval> Hours, Reservations;

            public Dock(string id, IReadOnlyList<string> palletIds,
                IReadOnlyList<Interval> hours, IReadOnlyList<Interval> reservations)
            {
                Id = id;
                PalletIds = palletIds;
                Hours = hours;
                Reservations = reservations;
            }
        }

        public readonly struct Slot
        {
            public readonly string DockId;
            public readonly long StartMinute, EndMinute, WaitMinutes;

            internal Slot(string id, long start, long duration, long arrival)
            {
                DockId = id;
                StartMinute = start;
                EndMinute = checked(start + duration);
                WaitMinutes = start - arrival;
            }
        }

        public static (Outcome Status, IReadOnlyList<CargoFit.Feature> Missing, Slot? Booking)
            Find(CargoFit.Feature? declared, string palletId, long arrivalMinute,
                long serviceMinutes, IReadOnlyList<Dock> docks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, fit.Missing, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, fit.Missing, null);

            if (!ValidId(palletId) || docks == null || arrivalMinute < 0 ||
                serviceMinutes <= 0 || serviceMinutes > long.MaxValue - arrivalMinute)
                return (Outcome.InvalidInput, fit.Missing, null);

            Slot? best = null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var dock in docks)
            {
                if (dock == null || !ValidId(dock.Id) || !ids.Add(dock.Id) ||
                    dock.PalletIds == null || !Valid(dock.Hours) || !Valid(dock.Reservations))
                    return (Outcome.InvalidInput, fit.Missing, null);

                bool accepts = false;
                foreach (string id in dock.PalletIds)
                {
                    if (!ValidId(id)) return (Outcome.InvalidInput, fit.Missing, null);
                    accepts |= id == palletId;
                }
                if (!accepts) continue;

                long? start = FirstStart(dock, arrivalMinute, serviceMinutes);
                if (!start.HasValue) continue;
                if (!best.HasValue || start.Value < best.Value.StartMinute ||
                    (start.Value == best.Value.StartMinute && string.CompareOrdinal(dock.Id, best.Value.DockId) < 0))
                    best = new Slot(dock.Id, start.Value, serviceMinutes, arrivalMinute);
            }
            return (best.HasValue ? Outcome.Found : Outcome.Infeasible, fit.Missing, best);
        }

        private static bool ValidId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim()) return false;
            foreach (char c in id)
                if (char.IsControl(c)) return false;
            return true;
        }

        private static bool Valid(IReadOnlyList<Interval> ranges)
        {
            if (ranges == null) return false;
            foreach (var range in ranges)
                if (range.FromMinute < 0 || range.ToMinute <= range.FromMinute) return false;
            return true;
        }

        private static List<Interval> Merge(IReadOnlyList<Interval> source)
        {
            var sorted = new List<Interval>(source);
            sorted.Sort((a, b) => a.FromMinute.CompareTo(b.FromMinute));
            var merged = new List<Interval>();
            foreach (var range in sorted)
            {
                int last = merged.Count - 1;
                if (last < 0 || range.FromMinute > merged[last].ToMinute)
                    merged.Add(range);
                else if (range.ToMinute > merged[last].ToMinute)
                    merged[last] = new Interval(merged[last].FromMinute, range.ToMinute);
            }
            return merged;
        }

        private static long? FirstStart(Dock dock, long arrival, long duration)
        {
            var busy = Merge(dock.Reservations);
            int i = 0;
            foreach (var open in Merge(dock.Hours))
            {
                long start = Math.Max(arrival, open.FromMinute);
                // Keep a reservation spanning the closing time for the next window.
                while (duration <= open.ToMinute - start)
                {
                    if (i == busy.Count || duration <= busy[i].FromMinute - start) return start;
                    if (busy[i].ToMinute >= open.ToMinute) break;
                    start = Math.Max(start, busy[i++].ToMinute);
                }
            }
            return null;
        }
    }
}
