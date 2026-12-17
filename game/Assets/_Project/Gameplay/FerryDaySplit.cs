using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FerryDaySplit
    {
        private const int MinutesPerDay = 24 * 60;

        public enum Status { Unknown, Incompatible, MissingData, InvalidRange, InvalidId, Overflow, Overlap, Success }

        public readonly struct Voyage
        {
            public readonly string Id;
            public readonly long Start;
            public readonly long End;

            public Voyage(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly int? TotalMinutes;
            public readonly IReadOnlyList<(string Id, int Minutes)> ByVoyage;

            internal Result(Status state, int? total = null, (string Id, int Minutes)[] rows = null)
            {
                State = state;
                TotalMinutes = total;
                ByVoyage = Array.AsReadOnly(rows ?? Array.Empty<(string, int)>());
            }
        }

        // Minute zero is midnight. A null schedule is unknown, an empty one is confirmed idle.
        public static Result Calculate(CargoFit.Feature? required, CargoFit.Feature? declared,
            long? midnight, IReadOnlyList<Voyage> voyages)
        {
            var fit = CargoFit.Check(required, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Unknown);
            if (!midnight.HasValue || voyages == null) return new Result(Status.MissingData);

            long start = midnight.Value;
            if (start < 0 || start % MinutesPerDay != 0) return new Result(Status.InvalidRange);
            if (start > long.MaxValue - MinutesPerDay) return new Result(Status.Overflow);
            long end = start + MinutesPerDay;

            var ordered = new Voyage[voyages.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < ordered.Length; i++)
            {
                var trip = voyages[i];
                if (string.IsNullOrWhiteSpace(trip.Id) || !ids.Add(trip.Id))
                    return new Result(Status.InvalidId);
                if (trip.Start < 0 || trip.End <= trip.Start) return new Result(Status.InvalidRange);
                ordered[i] = trip;
            }

            Array.Sort(ordered, (a, b) => a.Start != b.Start
                ? a.Start.CompareTo(b.Start) : string.CompareOrdinal(a.Id, b.Id));

            var rows = new (string Id, int Minutes)[ordered.Length];
            int total = 0;
            for (int i = 0; i < ordered.Length; i++)
            {
                var trip = ordered[i];
                // Validate the full schedule for this rig, including trips outside the day.
                if (i > 0 && trip.Start < ordered[i - 1].End) return new Result(Status.Overlap);
                long minutes = Math.Max(0L, Math.Min(end, trip.End) - Math.Max(start, trip.Start));
                rows[i] = (trip.Id, (int)minutes);
                total += (int)minutes; // Disjoint intersections sum to at most one day.
            }
            return new Result(Status.Success, total, rows);
        }
    }
}
