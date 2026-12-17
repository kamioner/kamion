using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PickupWindow
    {
        public enum Outcome { Unknown, Incompatible, Invalid, Overflow, NoWindow, Found }

        // All times are simulation minutes from one epoch. The end is exclusive.
        public readonly struct Interval
        {
            public readonly long? From, To;

            public Interval(long? from, long? to)
            {
                From = from;
                To = to;
            }

            internal bool Missing => !From.HasValue || !To.HasValue;
            internal bool Invalid => From < 0 || From >= To;
        }

        public readonly struct Window
        {
            public readonly string Id;
            public readonly Interval Hours;

            public Window(string id, long? open, long? close)
            {
                Id = id;
                Hours = new Interval(open, close);
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly string WindowId;
            public readonly long? Start, End;

            internal Result(Outcome status, string id = null, long? start = null, long? end = null)
            {
                Status = status;
                WindowId = id;
                Start = start;
                End = end;
            }
        }

        // Each window is an independent opportunity. Breaks apply to all windows.
        public static Result Find(CargoFit.Feature? declared, long? arrival, long? ready,
            long? duration, IReadOnlyList<Window> windows, IReadOnlyList<Interval> breaks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Outcome.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible || !arrival.HasValue ||
                !ready.HasValue || !duration.HasValue || windows == null || breaks == null)
                return new Result(Outcome.Unknown);

            bool invalid = arrival < 0 || ready < 0 || duration <= 0;
            foreach (var window in windows)
            {
                if (window.Id == null || window.Hours.Missing) return new Result(Outcome.Unknown);
                invalid |= string.IsNullOrWhiteSpace(window.Id) || window.Hours.Invalid;
            }

            var sorted = new List<Interval>(breaks.Count);
            foreach (var pause in breaks)
            {
                if (pause.Missing) return new Result(Outcome.Unknown);
                invalid |= pause.Invalid;
                sorted.Add(pause);
            }
            if (invalid) return new Result(Outcome.Invalid);
            sorted.Sort((a, b) => a.From.Value.CompareTo(b.From.Value));

            long earliest = Math.Max(arrival.Value, ready.Value);
            long length = duration.Value;
            if (earliest > long.MaxValue - length) return new Result(Outcome.Overflow);

            var best = new Result(Outcome.NoWindow);
            foreach (var window in windows)
            {
                long start = Math.Max(earliest, window.Hours.From.Value);
                long close = window.Hours.To.Value;
                if (start >= close) continue;

                // Compare gaps before adding length. Overlapping breaks can only advance start.
                foreach (var pause in sorted)
                {
                    if (pause.From >= close || pause.From.Value - start >= length) break;
                    start = Math.Max(start, pause.To.Value);
                    if (start >= close) break;
                }
                if (start >= close) continue;
                if (start > long.MaxValue - length)
                {
                    if (best.Status != Outcome.Found) best = new Result(Outcome.Overflow);
                    continue;
                }
                if (start + length > close) continue;
                if (best.Status != Outcome.Found || start < best.Start ||
                    (start == best.Start && string.CompareOrdinal(window.Id, best.WindowId) < 0))
                    best = new Result(Outcome.Found, window.Id, start, start + length);
            }
            return best;
        }
    }
}
