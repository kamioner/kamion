using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // All intervals are half-open, in minutes from simulation start.
    public static class LinenDockSlot
    {
        public enum Outcome { NotEvaluated, InvalidData, NoSlot, Found }

        public readonly struct Interval
        {
            public readonly long Start, End;

            public Interval(long start, long end)
            {
                Start = start;
                End = end;
            }

            internal bool Valid => Start >= 0 && End > Start;
        }

        public readonly struct Dock
        {
            public readonly string Id;
            public readonly Interval Hours;
            public readonly IReadOnlyList<Interval> Reservations;

            public Dock(string id, Interval hours, IReadOnlyList<Interval> reservations)
            {
                Id = id;
                Hours = hours;
                Reservations = reservations;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly string DockId;
            public readonly Interval? Slot;

            internal Result(CargoFit.Verdict fit, Outcome status, string dockId = null, Interval? slot = null)
            {
                Fit = fit;
                Status = status;
                DockId = dockId;
                Slot = slot;
            }
        }

        public static Result Find(CargoFit.Feature? declared, long arrival, long serviceMinutes,
            IReadOnlyList<Dock> docks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (arrival < 0 || serviceMinutes <= 0 || docks == null)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(fit, Outcome.NoSlot);
            foreach (var dock in docks)
            {
                if (string.IsNullOrWhiteSpace(dock.Id) || !ids.Add(dock.Id) ||
                    !dock.Hours.Valid || dock.Reservations == null)
                    return invalid;

                var busy = new List<Interval>(dock.Reservations);
                foreach (var reservation in busy)
                    if (!reservation.Valid) return invalid;

                busy.Sort((a, b) => a.Start.CompareTo(b.Start));
                long start = Math.Max(arrival, dock.Hours.Start);
                foreach (var reservation in busy)
                {
                    if (reservation.End <= start) continue;
                    if (reservation.Start - start >= serviceMinutes) break;
                    start = reservation.End;
                }

                // Check remaining time before adding, even at long.MaxValue.
                if (dock.Hours.End - start < serviceMinutes) continue;
                if (best.Slot is Interval previous &&
                    (start > previous.Start ||
                     (start == previous.Start && string.CompareOrdinal(dock.Id, best.DockId) >= 0)))
                    continue;

                best = new Result(fit, Outcome.Found, dock.Id, new Interval(start, start + serviceMinutes));
            }
            return best;
        }
    }
}
