using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HoneySeal
    {
        // Both identifiers are opaque, including case and leading zeros.
        public readonly struct Entry
        {
            public readonly string BucketId;
            public readonly string SealNumber;

            public Entry(string bucketId, string sealNumber)
            {
                BucketId = bucketId;
                SealNumber = sealNumber;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(BucketId)
                && !string.IsNullOrWhiteSpace(SealNumber);
        }

        public enum Outcome { NotChecked, InvalidData, Clear, Discrepancies }

        [Flags]
        public enum Issue { None = 0, Missing = 1, Foreign = 2, Replaced = 4, Conflict = 8 }

        public readonly struct Finding
        {
            public readonly string BucketId;
            public readonly Issue Issues;

            internal Finding(string bucketId, Issue issues)
            {
                BucketId = bucketId;
                Issues = issues;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly IReadOnlyList<Finding> Findings;

            internal Result(CargoFit.Verdict fit, Outcome status, List<Finding> findings = null)
            {
                Fit = fit;
                Status = status;
                Findings = findings == null ? (IReadOnlyList<Finding>)Array.Empty<Finding>()
                    : findings.AsReadOnly();
            }
        }

        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<Entry> manifest,
            IReadOnlyList<Entry> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotChecked);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (manifest == null || scans == null) return invalid;

            var expected = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var row in manifest)
            {
                if (!row.Valid || !expected.TryAdd(row.BucketId, row.SealNumber))
                    return invalid;
            }

            var observed = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (var scan in scans)
            {
                if (!scan.Valid) return invalid;
                if (!observed.TryGetValue(scan.BucketId, out var seals))
                {
                    seals = new HashSet<string>(StringComparer.Ordinal);
                    observed.Add(scan.BucketId, seals);
                }
                seals.Add(scan.SealNumber);
            }

            var findings = new List<Finding>();
            foreach (var id in expected.Keys)
                if (!observed.ContainsKey(id)) findings.Add(new Finding(id, Issue.Missing));

            foreach (var pair in observed)
            {
                var seals = pair.Value;
                var issues = seals.Count > 1 ? Issue.Conflict : Issue.None;
                if (!expected.TryGetValue(pair.Key, out var number))
                    issues |= Issue.Foreign;
                // A conflicting set proves replacement only if every reading differs.
                else if (!seals.Contains(number))
                    issues |= Issue.Replaced;

                if (issues != Issue.None) findings.Add(new Finding(pair.Key, issues));
            }

            findings.Sort((a, b) => string.CompareOrdinal(a.BucketId, b.BucketId));
            return new Result(fit, findings.Count == 0 ? Outcome.Clear : Outcome.Discrepancies, findings);
        }
    }
}
