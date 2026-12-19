using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapVisit
    {
        public enum Outcome { Skipped, InvalidData, NoSlot, Scheduled }

        // Half-open interval on the simulation timeline, in minutes.
        public readonly struct Window
        {
            public readonly long From, To;

            public Window(long from, long to)
            {
                From = from;
                To = to;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, long? Start, long? Wait) Plan(
            CargoFit.Feature? declared, long arrival, long unloadMinutes, long checkMinutes,
            IReadOnlyList<Window> caretaker, IReadOnlyList<Window> breaks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Skipped, null, null);

            if (arrival < 0 || unloadMinutes <= 0 || checkMinutes <= 0 ||
                unloadMinutes > long.MaxValue - checkMinutes ||
                !TryMerge(caretaker, out var presence) || !TryMerge(breaks, out var pauses))
                return (fit, Outcome.InvalidData, null, null);

            long duration = unloadMinutes + checkMinutes;
            int i = 0, j = 0;
            while (i < presence.Count && j < pauses.Count)
            {
                Window a = presence[i], b = pauses[j];
                long start = Math.Max(arrival, Math.Max(a.From, b.From));
                long end = Math.Min(a.To, b.To);
                // Subtraction avoids overflow even for arrivals near long.MaxValue.
                if (end - start >= duration)
                    return (fit, Outcome.Scheduled, start, start - arrival);

                // The earlier-ending window cannot overlap any later counterpart.
                if (a.To == end) i++;
                if (b.To == end) j++;
            }
            return (fit, Outcome.NoSlot, null, null);
        }

        private static bool TryMerge(IReadOnlyList<Window> source, out List<Window> merged)
        {
            merged = new List<Window>();
            if (source == null) return false;

            var sorted = new List<Window>(source);
            sorted.Sort((a, b) => a.From.CompareTo(b.From));
            foreach (var window in sorted)
            {
                if (window.From < 0 || window.To <= window.From) return false;
                int last = merged.Count - 1;
                if (last < 0 || merged[last].To < window.From)
                    merged.Add(window);
                else if (window.To > merged[last].To)
                    merged[last] = new Window(merged[last].From, window.To);
            }
            return true;
        }
    }
}
