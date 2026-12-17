using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailShunt
    {
        public enum Outcome { InvalidInput, Unknown, Incompatible, NoGap, Scheduled }

        public readonly struct Reservation
        {
            public readonly string Id;
            public readonly long Start;
            public readonly long End;

            public Reservation(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        // One yard tractor. All intervals are [start, end) in simulation minutes.
        public static (Outcome Status, (long Start, long End)? Slot) Find(
            CargoFit.Feature? declared, long detached, long closing, long duration,
            IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Outcome.Incompatible, null);

            if (detached < 0 || closing <= detached || duration <= 0 || reservations == null)
                return (Outcome.InvalidInput, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var busy = new List<Reservation>();
            foreach (var item in reservations)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                    item.Start < 0 || item.End <= item.Start)
                    return (Outcome.InvalidInput, null);
                if (item.Start < closing && item.End > detached) busy.Add(item);
            }

            busy.Sort((a, b) => a.Start != b.Start
                ? a.Start.CompareTo(b.Start)
                : string.CompareOrdinal(a.Id, b.Id));

            // Subtract before adding so even a closing time of long.MaxValue is safe.
            long cursor = detached;
            foreach (var item in busy)
            {
                if (item.Start - cursor >= duration) break;
                cursor = Math.Max(cursor, item.End);
            }

            if (closing - cursor < duration) return (Outcome.NoGap, null);
            return (Outcome.Scheduled, (cursor, cursor + duration));
        }
    }
}
