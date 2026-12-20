using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class CurlingTimerCustody
    {
        public enum Outcome
        {
            CargoBlocked,
            InvalidData,
            Clean,
            Discrepancy
        }

        public enum MismatchKind
        {
            SealMismatch = 1,
            ConflictingScans = 2
        }

        public readonly struct ManifestEntry
        {
            public readonly string KitId;
            public readonly string ExpectedSeal;

            public ManifestEntry(string kitId, string expectedSeal)
            {
                KitId = kitId;
                ExpectedSeal = expectedSeal;
            }
        }

        // Minute uses continuous simulation minutes (>= 0).
        public readonly struct ScanEvent
        {
            public readonly string EventId;
            public readonly string KitId;
            public readonly string Seal;
            public readonly long Minute;

            public ScanEvent(string eventId, string kitId, string seal, long minute)
            {
                EventId = eventId;
                KitId = kitId;
                Seal = seal;
                Minute = minute;
            }
        }

        public sealed class MatchedEntry
        {
            public string KitId { get; }
            public string Seal { get; }
            public ScanEvent FirstScan { get; }
            public int SkippedDuplicateCount { get; }

            internal MatchedEntry(string kitId, string seal, ScanEvent firstScan, int skippedDuplicateCount)
            {
                KitId = kitId;
                Seal = seal;
                FirstScan = firstScan;
                SkippedDuplicateCount = skippedDuplicateCount;
            }
        }

        public sealed class MissingEntry
        {
            public string KitId { get; }
            public string ExpectedSeal { get; }

            internal MissingEntry(string kitId, string expectedSeal)
            {
                KitId = kitId;
                ExpectedSeal = expectedSeal;
            }
        }

        public sealed class MismatchEntry
        {
            public string KitId { get; }
            public string ExpectedSeal { get; }
            public MismatchKind Reason { get; }
            public bool NeedsInspection { get; }
            public IReadOnlyList<ScanEvent> Scans { get; }
            public int SkippedDuplicateCount { get; }

            internal MismatchEntry(string kitId, string expectedSeal, MismatchKind reason,
                bool needsInspection, List<ScanEvent> scans, int skippedDuplicateCount)
            {
                KitId = kitId;
                ExpectedSeal = expectedSeal;
                Reason = reason;
                NeedsInspection = needsInspection;
                Scans = scans.AsReadOnly();
                SkippedDuplicateCount = skippedDuplicateCount;
            }
        }

        public sealed class ForeignEntry
        {
            public string KitId { get; }
            public bool HasConflict { get; }
            public bool NeedsInspection => HasConflict;
            public IReadOnlyList<ScanEvent> Scans { get; }
            public int SkippedDuplicateCount { get; }

            internal ForeignEntry(string kitId, bool hasConflict, List<ScanEvent> scans, int skippedDuplicateCount)
            {
                KitId = kitId;
                HasConflict = hasConflict;
                Scans = scans.AsReadOnly();
                SkippedDuplicateCount = skippedDuplicateCount;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<MatchedEntry> Matched { get; }
            public IReadOnlyList<MissingEntry> Missing { get; }
            public IReadOnlyList<MismatchEntry> Mismatched { get; }
            public IReadOnlyList<ForeignEntry> Foreign { get; }
            public IReadOnlyList<ScanEvent> SkippedDuplicates { get; }
            public IReadOnlyList<string> InspectionQueue { get; }
            public bool IsClean => Missing.Count == 0 && Mismatched.Count == 0 && Foreign.Count == 0;

            internal Report(
                List<MatchedEntry> matched,
                List<MissingEntry> missing,
                List<MismatchEntry> mismatched,
                List<ForeignEntry> foreign,
                List<ScanEvent> skippedDuplicates,
                List<string> inspectionQueue)
            {
                Matched = matched.AsReadOnly();
                Missing = missing.AsReadOnly();
                Mismatched = mismatched.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                SkippedDuplicates = skippedDuplicates.AsReadOnly();
                InspectionQueue = inspectionQueue.AsReadOnly();
            }
        }

        private sealed class KitHistory
        {
            public readonly HashSet<string> SeenSeals = new HashSet<string>(StringComparer.Ordinal);
            public readonly List<ScanEvent> DistinctScans = new List<ScanEvent>();
            public int SkippedDuplicateCount;
        }

        // CargoFit gate runs before input validation. Invalid data returns Outcome.InvalidData with no report.
        // Duplicate (KitId, Seal) scans are skipped; conflicting seals invalidate any earlier match and require inspection.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Report, string Error) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<ManifestEntry> manifest,
            IReadOnlyList<ScanEvent> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null, null);

            if (manifest == null)
                return (fit, Outcome.InvalidData, null, "Manifest cannot be null.");
            if (scans == null)
                return (fit, Outcome.InvalidData, null, "Scans cannot be null.");

            var expected = new SortedDictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < manifest.Count; i++)
            {
                ManifestEntry entry = manifest[i];
                if (string.IsNullOrWhiteSpace(entry.KitId))
                    return (fit, Outcome.InvalidData, null, $"Manifest entry at index {i} has blank kit ID.");
                if (string.IsNullOrWhiteSpace(entry.ExpectedSeal))
                    return (fit, Outcome.InvalidData, null, $"Manifest entry '{entry.KitId}' has blank expected seal.");
                if (expected.ContainsKey(entry.KitId))
                    return (fit, Outcome.InvalidData, null, $"Duplicate manifest kit ID '{entry.KitId}'.");
                expected.Add(entry.KitId, entry.ExpectedSeal);
            }

            var eventIds = new HashSet<string>(StringComparer.Ordinal);
            var indexedScans = new List<(ScanEvent Event, int InputIndex)>(scans.Count);
            for (int i = 0; i < scans.Count; i++)
            {
                ScanEvent ev = scans[i];
                if (string.IsNullOrWhiteSpace(ev.EventId))
                    return (fit, Outcome.InvalidData, null, $"Scan at index {i} has blank event ID.");
                if (!eventIds.Add(ev.EventId))
                    return (fit, Outcome.InvalidData, null, $"Duplicate scan event ID '{ev.EventId}'.");
                if (string.IsNullOrWhiteSpace(ev.KitId))
                    return (fit, Outcome.InvalidData, null, $"Scan '{ev.EventId}' has blank kit ID.");
                if (string.IsNullOrWhiteSpace(ev.Seal))
                    return (fit, Outcome.InvalidData, null, $"Scan '{ev.EventId}' has blank seal.");
                if (ev.Minute < 0)
                    return (fit, Outcome.InvalidData, null, $"Scan '{ev.EventId}' has negative minute {ev.Minute}.");
                indexedScans.Add((ev, i));
            }

            // Preserve event order chronologically; break equal-minute ties by input order.
            var orderedScans = indexedScans
                .OrderBy(x => x.Event.Minute)
                .ThenBy(x => x.InputIndex);

            var histories = new SortedDictionary<string, KitHistory>(StringComparer.Ordinal);
            var skippedDuplicates = new List<ScanEvent>();

            foreach (var item in orderedScans)
            {
                ScanEvent ev = item.Event;
                if (!histories.TryGetValue(ev.KitId, out KitHistory history))
                {
                    history = new KitHistory();
                    histories.Add(ev.KitId, history);
                }

                if (!history.SeenSeals.Add(ev.Seal))
                {
                    checked { history.SkippedDuplicateCount++; }
                    skippedDuplicates.Add(ev);
                    continue;
                }

                history.DistinctScans.Add(ev);
            }

            var matched = new List<MatchedEntry>();
            var missing = new List<MissingEntry>();
            var mismatched = new List<MismatchEntry>();
            var foreign = new List<ForeignEntry>();
            var inspectionQueue = new List<string>();

            foreach (var pair in expected)
            {
                string kitId = pair.Key;
                string expectedSeal = pair.Value;

                if (!histories.TryGetValue(kitId, out KitHistory history))
                {
                    missing.Add(new MissingEntry(kitId, expectedSeal));
                    continue;
                }

                if (history.DistinctScans.Count == 1)
                {
                    ScanEvent only = history.DistinctScans[0];
                    if (string.Equals(only.Seal, expectedSeal, StringComparison.Ordinal))
                    {
                        matched.Add(new MatchedEntry(kitId, only.Seal, only, history.SkippedDuplicateCount));
                    }
                    else
                    {
                        mismatched.Add(new MismatchEntry(
                            kitId, expectedSeal, MismatchKind.SealMismatch,
                            false, history.DistinctScans, history.SkippedDuplicateCount));
                    }
                }
                else
                {
                    // Multiple distinct seals invalidate any earlier match and require inspection.
                    mismatched.Add(new MismatchEntry(
                        kitId, expectedSeal, MismatchKind.ConflictingScans,
                        true, history.DistinctScans, history.SkippedDuplicateCount));
                    inspectionQueue.Add(kitId);
                }
            }

            foreach (var pair in histories)
            {
                if (expected.ContainsKey(pair.Key))
                    continue;

                KitHistory history = pair.Value;
                bool hasConflict = history.DistinctScans.Count > 1;
                foreign.Add(new ForeignEntry(pair.Key, hasConflict, history.DistinctScans, history.SkippedDuplicateCount));
                if (hasConflict)
                    inspectionQueue.Add(pair.Key);
            }

            inspectionQueue.Sort(StringComparer.Ordinal);
            var report = new Report(matched, missing, mismatched, foreign, skippedDuplicates, inspectionQueue);
            Outcome outcome = report.IsClean ? Outcome.Clean : Outcome.Discrepancy;
            return (fit, outcome, report, null);
        }
    }
}
