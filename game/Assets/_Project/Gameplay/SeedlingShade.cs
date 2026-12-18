using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SeedlingShade
    {
        public readonly struct Cover
        {
            public readonly string Id;
            public readonly long StartMinute;
            public readonly long EndMinute;

            public Cover(string id, long startMinute, long endMinute)
            {
                Id = id;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        public readonly struct Exposure
        {
            public readonly long LongestMinutes;
            public readonly long TotalMinutes;
            public readonly bool LimitExceeded;

            internal Exposure(long longest, long total, long limit)
            {
                LongestMinutes = longest;
                TotalMinutes = total;
                LimitExceeded = longest > limit;
            }
        }

        // Invalid data throws only after pallet compatibility has been established.
        public static (CargoFit.Verdict Status, Exposure? Result) Evaluate(
            CargoFit.Feature? declared, long startMinute, long endMinute,
            long continuousLimitMinutes, IReadOnlyList<Cover> covers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (startMinute < 0) throw new ArgumentOutOfRangeException(nameof(startMinute));
            if (endMinute <= startMinute) throw new ArgumentOutOfRangeException(nameof(endMinute));
            if (continuousLimitMinutes < 0) throw new ArgumentOutOfRangeException(nameof(continuousLimitMinutes));
            if (covers == null) throw new ArgumentNullException(nameof(covers));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var clipped = new List<Cover>();
            foreach (var cover in covers)
            {
                if (string.IsNullOrWhiteSpace(cover.Id) || !ids.Add(cover.Id))
                    throw new ArgumentException("Cover IDs must be nonempty and unique.", nameof(covers));
                if (cover.StartMinute < 0 || cover.EndMinute <= cover.StartMinute)
                    throw new ArgumentOutOfRangeException(nameof(covers));

                long start = Math.Max(startMinute, cover.StartMinute);
                long end = Math.Min(endMinute, cover.EndMinute);
                if (start < end) clipped.Add(new Cover(cover.Id, start, end));
            }

            clipped.Sort((a, b) =>
            {
                int order = a.StartMinute.CompareTo(b.StartMinute);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            // Cursor never retreats. Disjoint gaps sum to at most the trip duration.
            long cursor = startMinute, total = 0, longest = 0;
            foreach (var cover in clipped)
            {
                if (cover.StartMinute > cursor)
                {
                    long gap = cover.StartMinute - cursor;
                    total = checked(total + gap);
                    longest = Math.Max(longest, gap);
                }
                cursor = Math.Max(cursor, cover.EndMinute);
            }

            long tail = endMinute - cursor;
            return (fit.Status, new Exposure(Math.Max(longest, tail),
                checked(total + tail), continuousLimitMinutes));
        }
    }
}
