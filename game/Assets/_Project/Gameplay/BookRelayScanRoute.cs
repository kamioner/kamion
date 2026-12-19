using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookRelayScanRoute
    {
        public readonly struct Entry
        {
            public readonly string Code;
            public readonly string BranchId;

            public Entry(string code, string branchId)
            {
                Code = code;
                BranchId = branchId;
            }
        }

        public enum Outcome { Correct, WrongBranch, UnknownCode, Duplicate }

        public readonly struct Receipt
        {
            public readonly Entry Scan;
            // Null for a code outside the manifest, including repeated unknown codes.
            public readonly string ExpectedBranchId;
            public readonly Outcome Status;

            internal Receipt(Entry scan, string expectedBranchId, Outcome status)
            {
                Scan = scan;
                ExpectedBranchId = expectedBranchId;
                Status = status;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Receipt> Receipts { get; }
            public IReadOnlyList<Entry> Missing { get; }

            internal Report(List<Receipt> receipts, List<Entry> missing)
            {
                Receipts = receipts.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // Invalid records throw. A valid but unsuitable declaration yields no report.
        public static (CargoFit.Verdict Verdict, Report Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<Entry> manifest, IReadOnlyList<Entry> scans)
        {
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (scans == null) throw new ArgumentNullException(nameof(scans));
            if (manifest.Count == 0) throw new ArgumentException("Empty manifest.", nameof(manifest));

            var destinations = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                Validate(item, nameof(manifest));
                if (!destinations.TryAdd(item.Code, item.BranchId))
                    throw new ArgumentException("Duplicate crate code.", nameof(manifest));
            }

            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            foreach (var scan in scans) Validate(scan, nameof(scans));
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            // The first observation fixes the address. Re-scans cannot erase a misdelivery.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var receipts = new List<Receipt>();
            foreach (var scan in scans)
            {
                bool known = destinations.TryGetValue(scan.Code, out var expected);
                var status = !seen.Add(scan.Code) ? Outcome.Duplicate
                    : !known ? Outcome.UnknownCode
                    : expected == scan.BranchId ? Outcome.Correct : Outcome.WrongBranch;
                receipts.Add(new Receipt(scan, expected, status));
            }

            var missing = new List<Entry>();
            foreach (var item in manifest)
                if (!seen.Contains(item.Code)) missing.Add(item);
            missing.Sort((a, b) => string.CompareOrdinal(a.Code, b.Code));
            return (verdict, new Report(receipts, missing));
        }

        private static void Validate(Entry item, string parameter)
        {
            if (string.IsNullOrWhiteSpace(item.Code) || item.Code != item.Code.Trim() ||
                string.IsNullOrWhiteSpace(item.BranchId) || item.BranchId != item.BranchId.Trim())
                throw new ArgumentException("Invalid crate code or branch ID.", parameter);
        }
    }
}
