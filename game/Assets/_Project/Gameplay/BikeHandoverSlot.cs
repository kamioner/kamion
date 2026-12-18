using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BikeHandoverSlot
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSlot, Found }

        // Half-open intervals in simulation minutes from the same epoch.
        public readonly struct Window
        {
            public readonly long Start;
            public readonly long End;

            public Window(long start, long end)
            {
                Start = start;
                End = end;
            }
        }

        public static (Status Status, Window? Slot) Find(
            CargoFit.Feature? declared, long arrival, int bikeCount,
            long preparationMinutes, long minutesPerBike,
            IReadOnlyList<Window> driver, IReadOnlyList<Window> staff)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (arrival < 0 || bikeCount <= 0 || preparationMinutes < 0 || minutesPerBike < 0 ||
                minutesPerBike > (long.MaxValue - preparationMinutes) / bikeCount)
                return (Status.InvalidInput, null);

            long duration = preparationMinutes + bikeCount * minutesPerBike;
            if (duration == 0 || arrival > long.MaxValue - duration ||
                !TryMerge(driver, out var drivers) || !TryMerge(staff, out var shifts))
                return (Status.InvalidInput, null);

            int i = 0, j = 0;
            while (i < drivers.Count && j < shifts.Count)
            {
                Window a = drivers[i], b = shifts[j];
                long start = Math.Max(arrival, Math.Max(a.Start, b.Start));
                long end = Math.Min(a.End, b.End);
                if (end - start >= duration)
                    return (Status.Found, new Window(start, start + duration));

                // The earlier-ending window cannot overlap any later window on the other side.
                if (a.End <= b.End) i++;
                if (b.End <= a.End) j++;
            }
            return (Status.NoSlot, null);
        }

        private static bool TryMerge(IReadOnlyList<Window> source, out List<Window> merged)
        {
            merged = new List<Window>();
            if (source == null) return false;
            foreach (var window in source)
            {
                if (window.Start < 0 || window.End <= window.Start) return false;
                merged.Add(window);
            }

            merged.Sort((a, b) => a.Start.CompareTo(b.Start));
            int count = 0;
            for (int i = 0; i < merged.Count; i++)
            {
                Window next = merged[i];
                if (count == 0 || next.Start > merged[count - 1].End)
                    merged[count++] = next;
                else
                {
                    Window last = merged[count - 1];
                    merged[count - 1] = new Window(last.Start, Math.Max(last.End, next.End));
                }
            }
            merged.RemoveRange(count, merged.Count - count);
            return true;
        }
    }
}
