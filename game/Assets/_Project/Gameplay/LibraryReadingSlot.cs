using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryReadingSlot
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSlot, Found }

        public readonly struct Window
        {
            public readonly string Id;
            public readonly long From, To;

            public Window(string id, long from, long to)
            {
                Id = id;
                From = from;
                To = to;
            }
        }

        // All times are simulation minutes from one epoch. Windows are [From, To).
        public static (Status Outcome, long? Start, long? SpareMinutes) Find(
            CargoFit.Feature? declared, long arrival, long unloadMinutes,
            long meeting, IReadOnlyList<Window> windows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);

            if (arrival < 0 || unloadMinutes <= 0 || meeting < 0 || windows == null)
                return (Status.InvalidInput, null, null);

            var sorted = new List<Window>(windows.Count);
            foreach (var window in windows)
            {
                if (string.IsNullOrWhiteSpace(window.Id) || window.From < 0 || window.To <= window.From)
                    return (Status.InvalidInput, null, null);
                sorted.Add(window);
            }

            sorted.Sort((a, b) =>
            {
                int order = a.From.CompareTo(b.From);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            long start = arrival;
            long end = arrival;
            foreach (var window in sorted)
            {
                if (window.From >= meeting) break;
                if (window.From > end) start = window.From;
                end = Math.Max(end, window.To);

                // Compare spans before forming a finish time that could overflow.
                if (Math.Min(end, meeting) - start >= unloadMinutes)
                    return (Status.Found, start, meeting - start - unloadMinutes);
            }
            return (Status.NoSlot, null, null);
        }
    }
}
