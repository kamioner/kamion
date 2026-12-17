using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferBay
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSlot, Available }

        // Simulation minutes from a common epoch, [Start, End).
        public readonly struct Interval
        {
            public readonly long Start, End;
            public Interval(long start, long end) => (Start, End) = (start, end);
        }

        public readonly struct Bay
        {
            public readonly string Id;
            public readonly Interval[] Windows, Reservations;

            public Bay(string id, Interval[] windows, Interval[] reservations)
                => (Id, Windows, Reservations) = (id, windows, reservations);
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string BayId;
            public readonly Interval? Slot;

            internal Result(Status state, string bayId = null, Interval? slot = null)
                => (State, BayId, Slot) = (state, bayId, slot);
        }

        public static Result Find(CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Bay> bays)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);
            if (arrival < 0 || duration <= 0 || bays == null)
                return new Result(Status.InvalidInput);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(Status.NoSlot);
            foreach (var bay in bays)
            {
                if (string.IsNullOrWhiteSpace(bay.Id) || !ids.Add(bay.Id) ||
                    !Valid(bay.Windows) || !Valid(bay.Reservations))
                    return new Result(Status.InvalidInput);

                var start = FirstStart(bay, arrival, duration);
                if (!start.HasValue) continue;
                if (!best.Slot.HasValue || start.Value < best.Slot.Value.Start ||
                    (start.Value == best.Slot.Value.Start &&
                     StringComparer.Ordinal.Compare(bay.Id, best.BayId) < 0))
                    best = new Result(Status.Available, bay.Id,
                        new Interval(start.Value, checked(start.Value + duration)));
            }
            return best;
        }

        private static bool Valid(Interval[] ranges)
        {
            if (ranges == null) return false;
            foreach (var range in ranges)
                if (range.Start < 0 || range.End <= range.Start) return false;
            return true;
        }

        private static Interval[] Sorted(Interval[] input)
        {
            var copy = (Interval[])input.Clone();
            Array.Sort(copy, (a, b) => a.Start.CompareTo(b.Start));
            return copy;
        }

        private static long? FirstStart(Bay bay, long arrival, long duration)
        {
            var windows = Sorted(bay.Windows);
            var busy = Sorted(bay.Reservations);
            int next = 0;
            for (int i = 0; i < windows.Length; i++)
            {
                long start = Math.Max(arrival, windows[i].Start);
                long end = windows[i].End;
                while (i + 1 < windows.Length && windows[i + 1].Start <= end)
                    end = Math.Max(end, windows[++i].End);

                // Keep a reservation spanning the next window. Compare by subtraction
                // so even an impossible finish beyond long.MaxValue cannot wrap.
                while (duration <= end - start)
                {
                    if (next == busy.Length || duration <= busy[next].Start - start)
                        return start;
                    if (busy[next].End >= end) break;
                    start = Math.Max(start, busy[next++].End);
                }
            }
            return null;
        }
    }
}
