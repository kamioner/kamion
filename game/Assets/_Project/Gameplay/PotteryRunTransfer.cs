using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Compares expected kiln handover manifest tray IDs against recorded scan IDs.
    /// Final warning lists are unique and ordered by Ordinal ID.
    /// </summary>
    public static class PotteryRunTransfer
    {
        public enum Outcome
        {
            Unknown,
            Incompatible,
            InvalidInput,
            Matched,
            Discrepancy
        }

        public sealed class TransferReport
        {
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Unexpected { get; }
            public IReadOnlyList<string> Duplicates { get; }
            public int MatchedCount { get; }
            public bool IsExactMatch =>
                Missing.Count == 0 && Unexpected.Count == 0 && Duplicates.Count == 0;

            internal TransferReport(
                IReadOnlyList<string> missing,
                IReadOnlyList<string> unexpected,
                IReadOnlyList<string> duplicates,
                int matchedCount)
            {
                Missing = missing;
                Unexpected = unexpected;
                Duplicates = duplicates;
                MatchedCount = matchedCount;
            }
        }

        public readonly struct Result
        {
            public Outcome Status { get; }
            public CargoFit.Verdict Fit { get; }
            public TransferReport Report { get; }

            internal Result(Outcome status, CargoFit.Verdict fit, TransferReport report = null)
            {
                Status = status;
                Fit = fit;
                Report = report;
            }
        }

        /// <summary>
        /// Evaluates tray handover completeness. Empty manifest or invalid/duplicate
        /// manifest IDs return InvalidInput without a partial report.
        /// Empty scans are valid and report all manifest IDs as missing.
        /// A repeated foreign scan is listed once in both Unexpected and Duplicates.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<string> manifest,
            IReadOnlyList<string> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown)
                return new Result(Outcome.Unknown, fit);
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(Outcome.Incompatible, fit);

            if (manifest == null || manifest.Count == 0 || scans == null)
                return new Result(Outcome.InvalidInput, fit);

            var expected = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in manifest)
            {
                if (string.IsNullOrWhiteSpace(id) || !expected.Add(id))
                    return new Result(Outcome.InvalidInput, fit);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var unexpected = new SortedSet<string>(StringComparer.Ordinal);
            var duplicates = new SortedSet<string>(StringComparer.Ordinal);
            int matchedCount = 0;

            foreach (string scan in scans)
            {
                if (string.IsNullOrWhiteSpace(scan))
                    return new Result(Outcome.InvalidInput, fit);

                if (!seen.Add(scan))
                {
                    duplicates.Add(scan);
                    continue;
                }

                if (expected.Contains(scan))
                {
                    checked
                    {
                        matchedCount++;
                    }
                }
                else
                {
                    unexpected.Add(scan);
                }
            }

            var missing = new List<string>();
            foreach (string id in expected)
            {
                if (!seen.Contains(id))
                    missing.Add(id);
            }
            missing.Sort(StringComparer.Ordinal);

            var report = new TransferReport(
                ToReadOnly(missing),
                ToReadOnly(unexpected),
                ToReadOnly(duplicates),
                matchedCount);

            Outcome status = report.IsExactMatch ? Outcome.Matched : Outcome.Discrepancy;
            return new Result(status, fit, report);
        }

        private static IReadOnlyList<string> ToReadOnly(ICollection<string> items)
        {
            if (items.Count == 0)
                return Array.Empty<string>();
            return new List<string>(items).AsReadOnly();
        }
    }
}
