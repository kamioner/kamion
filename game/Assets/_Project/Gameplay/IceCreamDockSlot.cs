using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IceCreamDockSlot
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSlot, Found }

        public readonly struct Interval
        {
            public readonly long Start, End;
            public Interval(long start, long end) => (Start, End) = (start, end);
        }

        public readonly struct Dock
        {
            public readonly string Id;
            public readonly Interval Window;
            public readonly IReadOnlyList<Interval> Busy;

            public Dock(string id, Interval window, IReadOnlyList<Interval> busy)
                => (Id, Window, Busy) = (id, window, busy);
        }

        // All times are minutes from one epoch. Only Found carries a slot.
        public static (Outcome Status, string DockId, Interval? Slot) Find(
            CargoFit.Feature? declared, long arrival, long duration, IReadOnlyList<Dock> docks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null, null);
            if (docks == null || duration <= 0) return (Outcome.InvalidInput, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            Interval? best = null;
            foreach (var dock in docks)
            {
                if (string.IsNullOrWhiteSpace(dock.Id) || !ids.Add(dock.Id) ||
                    dock.Window.Start >= dock.Window.End || dock.Busy == null)
                    return (Outcome.InvalidInput, null, null);

                var busy = new List<Interval>(dock.Busy);
                foreach (var block in busy)
                    if (block.Start >= block.End) return (Outcome.InvalidInput, null, null);

                busy.Sort((a, b) => a.Start.CompareTo(b.Start));
                long start = Math.Max(arrival, dock.Window.Start);
                foreach (var block in busy)
                {
                    if (block.End <= start) continue;
                    if (Fits(start, duration, block.Start)) break;
                    // Overlapping blocks only advance the cursor beyond their union.
                    start = block.End;
                }

                if (!Fits(start, duration, dock.Window.End)) continue;
                if (!best.HasValue || start < best.Value.Start ||
                    (start == best.Value.Start && string.CompareOrdinal(dock.Id, bestId) < 0))
                {
                    bestId = dock.Id;
                    best = new Interval(start, checked(start + duration));
                }
            }
            return (best.HasValue ? Outcome.Found : Outcome.NoSlot, bestId, best);
        }

        private static bool Fits(long start, long duration, long limit)
            => start <= long.MaxValue - duration && start + duration <= limit;
    }
}
