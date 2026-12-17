using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PickupLabels
    {
        public enum Status { Unknown, Incompatible, Invalid, Compared }

        public readonly struct Scan
        {
            public readonly string StopId;
            public readonly string PalletId;

            public Scan(string stopId, string palletId)
            {
                StopId = stopId;
                PalletId = palletId;
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            // Null until compared. Empty means no discrepancies in that category.
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Unexpected { get; }
            public IReadOnlyList<string> Repeated { get; }

            internal Result(Status state) => State = state;

            internal Result(SortedSet<string> missing, SortedSet<string> unexpected,
                SortedSet<string> repeated) : this(Status.Compared)
            {
                Missing = new List<string>(missing).AsReadOnly();
                Unexpected = new List<string>(unexpected).AsReadOnly();
                Repeated = new List<string>(repeated).AsReadOnly();
            }
        }

        // Expected IDs belong only to stopId. Scans may span multiple stops.
        public static Result Check(CargoFit.Feature? declared, string stopId,
            IReadOnlyList<string> expected, IReadOnlyList<Scan> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible ||
                stopId == null || expected == null || scans == null)
                return new Result(Status.Unknown);
            if (string.IsNullOrWhiteSpace(stopId) || expected.Count < 0 || scans.Count < 0)
                return new Result(Status.Invalid);

            var missing = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in expected)
                if (string.IsNullOrWhiteSpace(id) || !missing.Add(id))
                    return new Result(Status.Invalid);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var unexpected = new SortedSet<string>(StringComparer.Ordinal);
            var repeated = new SortedSet<string>(StringComparer.Ordinal);
            foreach (Scan scan in scans)
            {
                if (string.IsNullOrWhiteSpace(scan.StopId))
                    return new Result(Status.Invalid);
                if (scan.StopId != stopId) continue;
                if (string.IsNullOrWhiteSpace(scan.PalletId))
                    return new Result(Status.Invalid);

                if (!seen.Add(scan.PalletId))
                    repeated.Add(scan.PalletId);
                else if (!missing.Remove(scan.PalletId))
                    unexpected.Add(scan.PalletId);
            }

            return new Result(missing, unexpected, repeated);
        }
    }
}
