using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Compares a carton delivery manifest against multiple quantity scans per lot.
    /// Reports shortages, surpluses, and foreign lots separately. Repeated scan IDs
    /// are rejected, and foreign lots never compensate for missing manifest cartons.
    /// Pure C# in Game.Gameplay with nested helper types and no Unity dependencies.
    /// </summary>
    public static class DairyHaulReceipt
    {
        public const CargoFit.Feature RequiredFeatures =
            CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        public enum Outcome
        {
            Unknown,
            Incompatible,
            InvalidData,
            Overflow,
            Discrepancy,
            Matched
        }

        public readonly struct ManifestLine
        {
            public readonly string LotId;
            public readonly long Cartons;

            public ManifestLine(string lotId, long cartons)
            {
                LotId = lotId;
                Cartons = cartons;
            }
        }

        public readonly struct ScanEntry
        {
            public readonly string ScanId;
            public readonly string LotId;
            public readonly long Cartons;

            public ScanEntry(string scanId, string lotId, long cartons)
            {
                ScanId = scanId;
                LotId = lotId;
                Cartons = cartons;
            }
        }

        public sealed class LotDifference
        {
            public string LotId { get; }
            public long ExpectedCartons { get; }
            public long ScannedCartons { get; }
            public long DifferenceCartons { get; }
            public IReadOnlyList<string> ScanIds { get; }

            internal LotDifference(
                string lotId,
                long expectedCartons,
                long scannedCartons,
                long differenceCartons,
                List<string> scanIds)
            {
                LotId = lotId;
                ExpectedCartons = expectedCartons;
                ScannedCartons = scannedCartons;
                DifferenceCartons = differenceCartons;
                ScanIds = Freeze(scanIds);
            }
        }

        public sealed class ForeignLot
        {
            public string LotId { get; }
            public long ScannedCartons { get; }
            public IReadOnlyList<string> ScanIds { get; }

            internal ForeignLot(string lotId, long scannedCartons, List<string> scanIds)
            {
                LotId = lotId;
                ScannedCartons = scannedCartons;
                ScanIds = Freeze(scanIds);
            }
        }

        public sealed class LotMatch
        {
            public string LotId { get; }
            public long Cartons { get; }
            public IReadOnlyList<string> ScanIds { get; }

            internal LotMatch(string lotId, long cartons, List<string> scanIds)
            {
                LotId = lotId;
                Cartons = cartons;
                ScanIds = Freeze(scanIds);
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<LotDifference> Shortages { get; }
            public IReadOnlyList<LotDifference> Surpluses { get; }
            public IReadOnlyList<ForeignLot> ForeignLots { get; }
            public IReadOnlyList<LotMatch> MatchedLots { get; }
            public IReadOnlyList<string> ProcessedScanIds { get; }
            public long TotalManifestCartons { get; }
            public long TotalScannedManifestCartons { get; }
            public long TotalScannedCartons { get; }
            public long TotalShortageCartons { get; }
            public long TotalSurplusCartons { get; }
            public long TotalForeignCartons { get; }

            internal Report(
                List<LotDifference> shortages,
                List<LotDifference> surpluses,
                List<ForeignLot> foreignLots,
                List<LotMatch> matchedLots,
                List<string> processedScanIds,
                long totalManifestCartons,
                long totalScannedManifestCartons,
                long totalScannedCartons,
                long totalShortageCartons,
                long totalSurplusCartons,
                long totalForeignCartons)
            {
                Shortages = Freeze(shortages);
                Surpluses = Freeze(surpluses);
                ForeignLots = Freeze(foreignLots);
                MatchedLots = Freeze(matchedLots);
                ProcessedScanIds = Freeze(processedScanIds);
                TotalManifestCartons = totalManifestCartons;
                TotalScannedManifestCartons = totalScannedManifestCartons;
                TotalScannedCartons = totalScannedCartons;
                TotalShortageCartons = totalShortageCartons;
                TotalSurplusCartons = totalSurplusCartons;
                TotalForeignCartons = totalForeignCartons;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public IReadOnlyList<CargoFit.Feature> MissingFeatures { get; }
            public Outcome Status { get; }
            public Report Summary { get; }
            public string Diagnostic { get; }

            internal Result(
                CargoFit.Verdict fit,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status,
                Report summary,
                string diagnostic)
            {
                Fit = fit;
                MissingFeatures = missingFeatures == null || missingFeatures.Count == 0
                    ? Array.Empty<CargoFit.Feature>()
                    : missingFeatures;
                Status = status;
                Summary = summary;
                Diagnostic = diagnostic;
            }
        }

        private sealed class ScanBucket
        {
            public long Total;
            public readonly List<string> ScanIds = new List<string>();
        }

        /// <summary>
        /// Reconciles a carton manifest against receipt scans without mutating inputs.
        /// Calls <see cref="CargoFit.Check"/> before inspecting manifest or scan data.
        /// </summary>
        /// <remarks>
        /// Validation rules:
        /// - <paramref name="manifest"/> must be non-null and non-empty with positive carton counts and unique lot IDs.
        /// - <paramref name="scans"/> must be non-null (may be empty) with positive carton counts and unique scan IDs.
        /// - All IDs must be non-whitespace and must not have leading or trailing whitespace.
        /// - Event order is preserved in <see cref="Report.ProcessedScanIds"/> and per-lot scan ID lists.
        /// - Difference and match lot lists are sorted using <see cref="StringComparer.Ordinal"/>.
        /// </remarks>
        public static Result Reconcile(
            CargoFit.Feature? declared,
            IReadOnlyList<ManifestLine> manifest,
            IReadOnlyList<ScanEntry> scans)
        {
            var fit = CargoFit.Check(RequiredFeatures, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return new Result(fit.Status, fit.Missing, Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(fit.Status, fit.Missing, Outcome.Incompatible, null, null);

            if (manifest == null || manifest.Count == 0)
                return Invalid(fit, "Manifest must be non-null and contain at least one lot.");
            if (scans == null)
                return Invalid(fit, "Scans collection must not be null.");

            // Validate all manifest rows and scan entries first so structural errors
            // and duplicate IDs take precedence over arithmetic overflow regardless of order.
            var expected = new SortedDictionary<string, long>(StringComparer.Ordinal);
            for (int i = 0; i < manifest.Count; i++)
            {
                var line = manifest[i];
                if (!IsValidId(line.LotId))
                    return Invalid(fit, "Manifest lot ID is null, whitespace, or untrimmed.");
                if (line.Cartons <= 0)
                    return Invalid(fit, "Manifest carton count must be positive for lot " + line.LotId + ".");
                if (expected.ContainsKey(line.LotId))
                    return Invalid(fit, "Duplicate manifest lot ID: " + line.LotId + ".");
                expected.Add(line.LotId, line.Cartons);
            }

            var seenScanIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < scans.Count; i++)
            {
                var scan = scans[i];
                if (!IsValidId(scan.ScanId))
                    return Invalid(fit, "Scan ID is null, whitespace, or untrimmed.");
                if (!seenScanIds.Add(scan.ScanId))
                    return Invalid(fit, "Duplicate scan ID: " + scan.ScanId + ".");
                if (!IsValidId(scan.LotId))
                    return Invalid(fit, "Scan lot ID is null, whitespace, or untrimmed for scan " + scan.ScanId + ".");
                if (scan.Cartons <= 0)
                    return Invalid(fit, "Scan carton count must be positive for scan " + scan.ScanId + ".");
            }

            long totalManifest = 0;
            foreach (var item in expected)
            {
                if (!TryAddChecked(totalManifest, item.Value, out totalManifest))
                    return Overflow(fit, "Total manifest cartons overflow Int64.");
            }

            var scannedByLot = new SortedDictionary<string, ScanBucket>(StringComparer.Ordinal);
            var processedScanIds = new List<string>(scans.Count);
            for (int i = 0; i < scans.Count; i++)
            {
                var scan = scans[i];
                if (!scannedByLot.TryGetValue(scan.LotId, out var bucket))
                {
                    bucket = new ScanBucket();
                    scannedByLot.Add(scan.LotId, bucket);
                }

                if (!TryAddChecked(bucket.Total, scan.Cartons, out long nextTotal))
                    return Overflow(fit, "Scanned cartons overflow Int64 for lot " + scan.LotId + ".");

                bucket.Total = nextTotal;
                bucket.ScanIds.Add(scan.ScanId);
                processedScanIds.Add(scan.ScanId);
            }

            var shortages = new List<LotDifference>();
            var surpluses = new List<LotDifference>();
            var foreignLots = new List<ForeignLot>();
            var matchedLots = new List<LotMatch>();

            long totalScannedManifest = 0;
            long totalShortage = 0;
            long totalSurplus = 0;
            long totalForeign = 0;

            foreach (var item in expected)
            {
                string lotId = item.Key;
                long expectedCartons = item.Value;
                long scannedCartons = 0;
                List<string> lotScanIds = null;

                if (scannedByLot.TryGetValue(lotId, out var bucket))
                {
                    scannedCartons = bucket.Total;
                    lotScanIds = bucket.ScanIds;
                }

                if (!TryAddChecked(totalScannedManifest, scannedCartons, out totalScannedManifest))
                    return Overflow(fit, "Total scanned manifest cartons overflow Int64.");

                if (scannedCartons < expectedCartons)
                {
                    long shortage = expectedCartons - scannedCartons;
                    if (!TryAddChecked(totalShortage, shortage, out totalShortage))
                        return Overflow(fit, "Total shortage cartons overflow Int64.");
                    shortages.Add(new LotDifference(lotId, expectedCartons, scannedCartons, shortage, lotScanIds));
                }
                else if (scannedCartons > expectedCartons)
                {
                    long surplus = scannedCartons - expectedCartons;
                    if (!TryAddChecked(totalSurplus, surplus, out totalSurplus))
                        return Overflow(fit, "Total surplus cartons overflow Int64.");
                    surpluses.Add(new LotDifference(lotId, expectedCartons, scannedCartons, surplus, lotScanIds));
                }
                else
                {
                    matchedLots.Add(new LotMatch(lotId, expectedCartons, lotScanIds));
                }
            }

            foreach (var item in scannedByLot)
            {
                if (expected.ContainsKey(item.Key))
                    continue;

                if (!TryAddChecked(totalForeign, item.Value.Total, out totalForeign))
                    return Overflow(fit, "Total foreign cartons overflow Int64.");
                foreignLots.Add(new ForeignLot(item.Key, item.Value.Total, item.Value.ScanIds));
            }

            if (!TryAddChecked(totalScannedManifest, totalForeign, out long totalScanned))
                return Overflow(fit, "Total scanned cartons overflow Int64.");

            bool hasDiscrepancy = shortages.Count > 0 || surpluses.Count > 0 || foreignLots.Count > 0;
            var report = new Report(
                shortages,
                surpluses,
                foreignLots,
                matchedLots,
                processedScanIds,
                totalManifest,
                totalScannedManifest,
                totalScanned,
                totalShortage,
                totalSurplus,
                totalForeign);

            return new Result(
                fit.Status,
                fit.Missing,
                hasDiscrepancy ? Outcome.Discrepancy : Outcome.Matched,
                report,
                null);
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                string.Equals(id, id.Trim(), StringComparison.Ordinal);
        }

        private static bool TryAddChecked(long left, long right, out long sum)
        {
            if (right > long.MaxValue - left)
            {
                sum = 0;
                return false;
            }
            sum = left + right;
            return true;
        }

        private static IReadOnlyList<T> Freeze<T>(List<T> items)
        {
            return items == null || items.Count == 0
                ? Array.Empty<T>()
                : items.AsReadOnly();
        }

        private static Result Invalid((CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> Missing) fit, string diagnostic)
        {
            return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null, diagnostic);
        }

        private static Result Overflow((CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> Missing) fit, string diagnostic)
        {
            return new Result(fit.Status, fit.Missing, Outcome.Overflow, null, diagnostic);
        }
    }
}
