using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourAccess
    {
        public readonly struct Entrance
        {
            public readonly string Id;
            public readonly long WidthMm, HeightMm, DistanceMm;

            public Entrance(string id, long widthMm, long heightMm, long distanceMm)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
                DistanceMm = distanceMm;
            }
        }

        public readonly struct Rejection
        {
            public readonly string Id;
            public readonly long MissingWidthMm, MissingHeightMm;

            internal Rejection(string id, long width, long height)
            {
                Id = id;
                MissingWidthMm = width;
                MissingHeightMm = height;
            }
        }

        public sealed class Result
        {
            // Null means no passage, including an empty list of entrances.
            public Entrance? Selected { get; }
            public IReadOnlyList<Rejection> Rejected { get; }

            internal Result(Entrance? selected, List<Rejection> rejected)
            {
                Selected = selected;
                Rejected = rejected.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Status, Result Access) Choose(
            CargoFit.Feature? declared, long widthMm, long heightMm,
            long totalWidthMarginMm, long heightMarginMm, IReadOnlyList<Entrance> entrances)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (entrances == null) throw new ArgumentNullException(nameof(entrances));
            if (widthMm <= 0) throw new ArgumentOutOfRangeException(nameof(widthMm));
            if (heightMm <= 0) throw new ArgumentOutOfRangeException(nameof(heightMm));
            if (totalWidthMarginMm < 0) throw new ArgumentOutOfRangeException(nameof(totalWidthMarginMm));
            if (heightMarginMm < 0) throw new ArgumentOutOfRangeException(nameof(heightMarginMm));

            long requiredWidth = checked(widthMm + totalWidthMarginMm);
            long requiredHeight = checked(heightMm + heightMarginMm);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rejected = new List<Rejection>();
            Entrance? best = null;
            foreach (var entry in entrances)
            {
                if (string.IsNullOrWhiteSpace(entry.Id) || entry.Id != entry.Id.Trim() || !ids.Add(entry.Id))
                    throw new ArgumentException("Expected unique, nonblank, trimmed IDs.", nameof(entrances));
                if (entry.WidthMm <= 0 || entry.HeightMm <= 0 || entry.DistanceMm < 0)
                    throw new ArgumentOutOfRangeException(nameof(entrances), entry.Id);

                long widthGap = Math.Max(0, requiredWidth - entry.WidthMm);
                long heightGap = Math.Max(0, requiredHeight - entry.HeightMm);
                if (widthGap != 0 || heightGap != 0)
                {
                    rejected.Add(new Rejection(entry.Id, widthGap, heightGap));
                    continue;
                }

                if (!best.HasValue || entry.DistanceMm < best.Value.DistanceMm ||
                    (entry.DistanceMm == best.Value.DistanceMm && string.CompareOrdinal(entry.Id, best.Value.Id) < 0))
                    best = entry;
            }
            return (status, new Result(best, rejected));
        }
    }
}
