using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BikeNightBalance
    {
        public const int MinutesPerDay = 1440;
        public enum Status { Unknown, Incompatible, InvalidInput, Success }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Unplanned { get; }
            public IReadOnlyList<string> Repeated { get; }

            internal Result(Status state, SortedSet<string> missing = null,
                SortedSet<string> unplanned = null, SortedSet<string> repeated = null)
            {
                State = state;
                Missing = Snapshot(missing);
                Unplanned = Snapshot(unplanned);
                Repeated = Snapshot(repeated);
            }

            private static IReadOnlyList<string> Snapshot(SortedSet<string> ids)
            {
                if (ids == null || ids.Count == 0) return Array.Empty<string>();
                return new List<string>(ids).AsReadOnly();
            }
        }

        // Day zero begins at minute zero. Expected IDs form a set.
        public static Result Check(CargoFit.Feature? declared, long day,
            IReadOnlyList<string> expected, IReadOnlyList<(string Id, long Minute)> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            if (day < 0 || day > long.MaxValue / MinutesPerDay || expected == null || scans == null)
                return new Result(Status.InvalidInput);

            var missing = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in expected)
            {
                if (string.IsNullOrWhiteSpace(id)) return new Result(Status.InvalidInput);
                missing.Add(id);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var unplanned = new SortedSet<string>(StringComparer.Ordinal);
            var repeated = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var scan in scans)
            {
                if (scan.Minute < 0 || string.IsNullOrWhiteSpace(scan.Id))
                    return new Result(Status.InvalidInput);

                // Division avoids overflowing the upper bound of the last day.
                if (scan.Minute / MinutesPerDay != day) continue;
                if (!seen.Add(scan.Id)) repeated.Add(scan.Id);
                else if (!missing.Remove(scan.Id)) unplanned.Add(scan.Id);
            }

            return new Result(Status.Success, missing, unplanned, repeated);
        }
    }
}
