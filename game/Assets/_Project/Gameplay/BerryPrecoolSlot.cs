using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryPrecoolSlot
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, Infeasible, Found }

        // Absolute simulation minutes, [FromMinute, ToMinute).
        public readonly struct Interval
        {
            public readonly long FromMinute, ToMinute;

            public Interval(long fromMinute, long toMinute)
            {
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }

            internal bool Valid => FromMinute >= 0 && ToMinute > FromMinute;
        }

        public readonly struct Block
        {
            public readonly string Id;
            public readonly Interval Time;

            public Block(string id, long fromMinute, long toMinute)
            {
                Id = id;
                Time = new Interval(fromMinute, toMinute);
            }
        }

        public static (Outcome Status, IReadOnlyList<CargoFit.Feature> Missing, Interval? Slot)
            Find(CargoFit.Feature? declared, Interval availability, long departureMinute,
                long durationMinutes, IReadOnlyList<Block> occupied)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, fit.Missing, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, fit.Missing, null);

            if (!availability.Valid || departureMinute < 0 || durationMinutes <= 0 ||
                durationMinutes > long.MaxValue - availability.FromMinute || occupied == null)
                return (Outcome.InvalidInput, fit.Missing, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var blocks = new List<Block>();
            foreach (var block in occupied)
            {
                if (!ValidId(block.Id) || !ids.Add(block.Id) || !block.Time.Valid)
                    return (Outcome.InvalidInput, fit.Missing, null);
                blocks.Add(block);
            }

            blocks.Sort((a, b) =>
            {
                int order = b.Time.ToMinute.CompareTo(a.Time.ToMinute);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            // Sweep backwards. Moving the deadline left absorbs overlapping blocks.
            long end = Math.Min(availability.ToMinute, departureMinute);
            foreach (var block in blocks)
            {
                if (block.Time.FromMinute >= end) continue;
                if (end - block.Time.ToMinute >= durationMinutes) break;
                end = block.Time.FromMinute;
            }

            if (end - availability.FromMinute < durationMinutes)
                return (Outcome.Infeasible, fit.Missing, null);
            return (Outcome.Found, fit.Missing, new Interval(end - durationMinutes, end));
        }

        private static bool ValidId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim()) return false;
            foreach (char c in id)
                if (char.IsControl(c)) return false;
            return true;
        }
    }
}
