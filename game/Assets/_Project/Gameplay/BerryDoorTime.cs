using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryDoorTime
    {
        public enum Wing { Left, Right }

        public readonly struct Opening
        {
            public readonly string Id;
            public readonly Wing Door;
            public readonly long FromMinute;
            public readonly long ToMinute;

            public Opening(string id, Wing door, long fromMinute, long toMinute)
            {
                Id = id;
                Door = door;
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }
        }

        // Absolute simulation minutes [from, to), including stops across midnight.
        // Invalid input throws ArgumentException. Only compatible trips have durations.
        public static (CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> Missing,
            long? TotalMinutes, long? LongestMinutes) Measure(long stopFromMinute,
            long stopToMinute, IReadOnlyList<Opening> openings, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, fit.Missing, null, null);

            if (stopFromMinute < 0) throw new ArgumentOutOfRangeException(nameof(stopFromMinute));
            if (stopToMinute <= stopFromMinute) throw new ArgumentOutOfRangeException(nameof(stopToMinute));
            if (openings == null) throw new ArgumentNullException(nameof(openings));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var clipped = new List<Opening>();
            foreach (var item in openings)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
                    throw new ArgumentException("Opening IDs must be nonempty and unique.", nameof(openings));
                if (item.Door != Wing.Left && item.Door != Wing.Right)
                    throw new ArgumentException("Unknown door wing.", nameof(openings));
                if (item.FromMinute < 0 || item.ToMinute <= item.FromMinute)
                    throw new ArgumentException("Invalid opening interval.", nameof(openings));

                long from = Math.Max(stopFromMinute, item.FromMinute);
                long to = Math.Min(stopToMinute, item.ToMinute);
                if (from < to) clipped.Add(new Opening(item.Id, item.Door, from, to));
            }

            clipped.Sort((a, b) => a.FromMinute != b.FromMinute
                ? a.FromMinute.CompareTo(b.FromMinute)
                : string.CompareOrdinal(a.Id, b.Id));

            // Only count the uncovered tail. Touching intervals keep the same run.
            long total = 0, longest = 0, start = 0, end = 0;
            foreach (var item in clipped)
            {
                if (item.FromMinute > end)
                    start = end = item.FromMinute;
                if (item.ToMinute <= end) continue;

                total = checked(total + (item.ToMinute - end));
                end = item.ToMinute;
                longest = Math.Max(longest, end - start);
            }
            return (fit.Status, fit.Missing, total, longest);
        }
    }
}
