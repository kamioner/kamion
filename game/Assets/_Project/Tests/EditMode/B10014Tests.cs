using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using ManifestEntry = Game.Gameplay.CurlingTimerCustody.ManifestEntry;
using ScanEvent = Game.Gameplay.CurlingTimerCustody.ScanEvent;

namespace Game.Tests.EditMode
{
    public class B10014Tests
    {
        // WORKING_VALUE: fictional tournament timer kits, seals and simulation minutes.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ClassifiesMatchedMissingForeignMismatchAndSkipsDuplicates()
        {
            var manifest = new[]
            {
                new ManifestEntry("T-04", "SEAL-400"),
                new ManifestEntry("T-01", "SEAL-100"),
                new ManifestEntry("T-03", "SEAL-300"),
                new ManifestEntry("T-02", "SEAL-200")
            };
            var scans = new[]
            {
                new ScanEvent("E-01", "T-01", "SEAL-100", 10),
                new ScanEvent("E-02", "T-01", "SEAL-100", 12),
                new ScanEvent("E-03", "T-03", "SEAL-399", 15),
                new ScanEvent("E-04", "T-99", "SEAL-900", 18),
                new ScanEvent("E-05", "T-99", "SEAL-900", 19),
                new ScanEvent("E-06", "T-04", "SEAL-400", 20),
                new ScanEvent("E-07", "T-04", "SEAL-401", 25)
            };

            var result = CurlingTimerCustody.Evaluate(Pallets, manifest, scans);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(CurlingTimerCustody.Outcome.Discrepancy, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Report);
            Assert.IsFalse(result.Report.IsClean);

            // Matched: only T-01
            Assert.AreEqual(1, result.Report.Matched.Count);
            Assert.AreEqual("T-01", result.Report.Matched[0].KitId);
            Assert.AreEqual("SEAL-100", result.Report.Matched[0].Seal);
            Assert.AreEqual("E-01", result.Report.Matched[0].FirstScan.EventId);
            Assert.AreEqual(1, result.Report.Matched[0].SkippedDuplicateCount);

            // Missing: only T-02
            Assert.AreEqual(1, result.Report.Missing.Count);
            Assert.AreEqual("T-02", result.Report.Missing[0].KitId);
            Assert.AreEqual("SEAL-200", result.Report.Missing[0].ExpectedSeal);

            // Mismatched: T-03 (SealMismatch), T-04 (ConflictingScans)
            Assert.AreEqual(2, result.Report.Mismatched.Count);
            var t03 = result.Report.Mismatched[0];
            Assert.AreEqual("T-03", t03.KitId);
            Assert.AreEqual(CurlingTimerCustody.MismatchKind.SealMismatch, t03.Reason);
            Assert.IsFalse(t03.NeedsInspection);
            Assert.AreEqual(1, t03.Scans.Count);
            Assert.AreEqual("SEAL-399", t03.Scans[0].Seal);

            var t04 = result.Report.Mismatched[1];
            Assert.AreEqual("T-04", t04.KitId);
            Assert.AreEqual(CurlingTimerCustody.MismatchKind.ConflictingScans, t04.Reason);
            Assert.IsTrue(t04.NeedsInspection);
            Assert.AreEqual(2, t04.Scans.Count);
            Assert.AreEqual("SEAL-400", t04.Scans[0].Seal);
            Assert.AreEqual("SEAL-401", t04.Scans[1].Seal);

            // Foreign: T-99 (no conflict)
            Assert.AreEqual(1, result.Report.Foreign.Count);
            Assert.AreEqual("T-99", result.Report.Foreign[0].KitId);
            Assert.IsFalse(result.Report.Foreign[0].HasConflict);
            Assert.IsFalse(result.Report.Foreign[0].NeedsInspection);
            Assert.AreEqual(1, result.Report.Foreign[0].SkippedDuplicateCount);

            // Skipped duplicates and inspection queue
            Assert.AreEqual("E-02,E-05", string.Join(",", result.Report.SkippedDuplicates.Select(s => s.EventId)));
            Assert.AreEqual("T-04", string.Join(",", result.Report.InspectionQueue));

            // Input arrays remain untouched
            Assert.AreEqual("T-04,T-01,T-03,T-02", string.Join(",", manifest.Select(m => m.KitId)));
            Assert.AreEqual("E-01,E-02,E-03,E-04,E-05,E-06,E-07", string.Join(",", scans.Select(s => s.EventId)));
        }

        [Test]
        public void BoundaryRepeatScanWithDifferentSealInvalidatesPriorMatch()
        {
            var manifest = new[] { new ManifestEntry("TMR-01", "S-100") };
            var scans = new[]
            {
                new ScanEvent("S1", "TMR-01", "S-100", 30),
                new ScanEvent("S2", "TMR-01", "S-100", 31),
                new ScanEvent("S3", "TMR-01", "S-999", 40),
                new ScanEvent("S4", "TMR-01", "S-999", 41),
                new ScanEvent("S5", "TMR-01", "S-100", 42)
            };

            var result = CurlingTimerCustody.Evaluate(Pallets, manifest, scans);

            Assert.AreEqual(CurlingTimerCustody.Outcome.Discrepancy, result.Status);
            Assert.IsFalse(result.Report.IsClean);
            Assert.AreEqual(0, result.Report.Matched.Count);
            Assert.AreEqual(0, result.Report.Missing.Count);
            Assert.AreEqual(0, result.Report.Foreign.Count);
            Assert.AreEqual(1, result.Report.Mismatched.Count);

            var mismatch = result.Report.Mismatched[0];
            Assert.AreEqual("TMR-01", mismatch.KitId);
            Assert.AreEqual("S-100", mismatch.ExpectedSeal);
            Assert.AreEqual(CurlingTimerCustody.MismatchKind.ConflictingScans, mismatch.Reason);
            Assert.IsTrue(mismatch.NeedsInspection);
            Assert.AreEqual("S1,S3", string.Join(",", mismatch.Scans.Select(s => s.EventId)));
            Assert.AreEqual(3, mismatch.SkippedDuplicateCount);
            Assert.AreEqual("S2,S4,S5", string.Join(",", result.Report.SkippedDuplicates.Select(s => s.EventId)));
            Assert.AreEqual("TMR-01", string.Join(",", result.Report.InspectionQueue));
        }

        [Test]
        public void CleanManifestWithDuplicateIdenticalScansReturnsClean()
        {
            var manifest = new[]
            {
                new ManifestEntry("K-B", "PB"),
                new ManifestEntry("K-A", "PA")
            };
            var scans = new[]
            {
                new ScanEvent("E1", "K-A", "PA", 0),
                new ScanEvent("E2", "K-A", "PA", 0),
                new ScanEvent("E3", "K-B", "PB", 5)
            };

            var result = CurlingTimerCustody.Evaluate(Pallets, manifest, scans);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(CurlingTimerCustody.Outcome.Clean, result.Status);
            Assert.IsTrue(result.Report.IsClean);
            Assert.AreEqual("K-A,K-B", string.Join(",", result.Report.Matched.Select(m => m.KitId)));
            Assert.AreEqual(0, result.Report.Missing.Count);
            Assert.AreEqual(0, result.Report.Mismatched.Count);
            Assert.AreEqual(0, result.Report.Foreign.Count);
            Assert.AreEqual(0, result.Report.InspectionQueue.Count);
            Assert.AreEqual("E2", string.Join(",", result.Report.SkippedDuplicates.Select(s => s.EventId)));
        }

        [Test]
        public void EmptyManifestAndEmptyScansIsClean()
        {
            var result = CurlingTimerCustody.Evaluate(Pallets, Array.Empty<ManifestEntry>(), Array.Empty<ScanEvent>());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(CurlingTimerCustody.Outcome.Clean, result.Status);
            Assert.IsTrue(result.Report.IsClean);
            Assert.AreEqual(0, result.Report.Matched.Count);
            Assert.AreEqual(0, result.Report.SkippedDuplicates.Count);
        }

        [Test]
        public void ForeignKitWithConflictingSealsIsMarkedForInspection()
        {
            var manifest = Array.Empty<ManifestEntry>();
            var scans = new[]
            {
                new ScanEvent("E1", "X-2", "A", 10),
                new ScanEvent("E2", "X-2", "B", 11),
                new ScanEvent("E3", "X-1", "C", 12)
            };

            var result = CurlingTimerCustody.Evaluate(Pallets, manifest, scans);

            Assert.AreEqual(CurlingTimerCustody.Outcome.Discrepancy, result.Status);
            Assert.AreEqual(2, result.Report.Foreign.Count);
            Assert.AreEqual("X-1", result.Report.Foreign[0].KitId);
            Assert.IsFalse(result.Report.Foreign[0].HasConflict);
            Assert.IsFalse(result.Report.Foreign[0].NeedsInspection);
            Assert.AreEqual("X-2", result.Report.Foreign[1].KitId);
            Assert.IsTrue(result.Report.Foreign[1].HasConflict);
            Assert.IsTrue(result.Report.Foreign[1].NeedsInspection);
            Assert.AreEqual("A,B", string.Join(",", result.Report.Foreign[1].Scans.Select(s => s.Seal)));
            Assert.AreEqual("X-2", string.Join(",", result.Report.InspectionQueue));
        }

        [Test]
        public void LaterMatchingScanDoesNotClearEarlierConflict()
        {
            var manifest = new[] { new ManifestEntry("K-1", "S-OK") };
            var scans = new[]
            {
                new ScanEvent("E1", "K-1", "S-BAD", 5),
                new ScanEvent("E2", "K-1", "S-OK", 6)
            };

            var result = CurlingTimerCustody.Evaluate(Pallets, manifest, scans);

            Assert.AreEqual(0, result.Report.Matched.Count);
            Assert.AreEqual(1, result.Report.Mismatched.Count);
            Assert.AreEqual(CurlingTimerCustody.MismatchKind.ConflictingScans, result.Report.Mismatched[0].Reason);
            Assert.IsTrue(result.Report.Mismatched[0].NeedsInspection);
            Assert.AreEqual("E1,E2", string.Join(",", result.Report.Mismatched[0].Scans.Select(s => s.EventId)));
        }

        [Test]
        public void OrdersEventsByMinuteAndRepeatsAcrossPermutationsWithOrdinalTies()
        {
            var manifest = new[]
            {
                new ManifestEntry("a", "S1"),
                new ManifestEntry("Z", "S2"),
                new ManifestEntry("A", "S3")
            };
            var forward = new[]
            {
                new ScanEvent("E1", "a", "S1", 10),
                new ScanEvent("E2", "a", "X", 20),
                new ScanEvent("E3", "Z", "S2", 15),
                new ScanEvent("E4", "A", "S3", 5),
                new ScanEvent("E5", "A", "Y", 15)
            };
            var reversed = forward.Reverse().ToArray();

            var r1 = CurlingTimerCustody.Evaluate(Pallets, manifest, forward);
            var r2 = CurlingTimerCustody.Evaluate(Pallets, manifest.Reverse().ToArray(), reversed);

            Assert.AreEqual("Z", string.Join(",", r1.Report.Matched.Select(m => m.KitId)));
            Assert.AreEqual("Z", string.Join(",", r2.Report.Matched.Select(m => m.KitId)));
            Assert.AreEqual("A,a", string.Join(",", r1.Report.InspectionQueue));
            Assert.AreEqual("A,a", string.Join(",", r2.Report.InspectionQueue));
            Assert.AreEqual("E4,E5", string.Join(",", r1.Report.Mismatched[0].Scans.Select(s => s.EventId)));
            Assert.AreEqual("E4,E5", string.Join(",", r2.Report.Mismatched[0].Scans.Select(s => s.EventId)));
            Assert.AreEqual("E1,E2", string.Join(",", r1.Report.Mismatched[1].Scans.Select(s => s.EventId)));
            Assert.AreEqual("E1,E2", string.Join(",", r2.Report.Mismatched[1].Scans.Select(s => s.EventId)));

            // Equal-minute events preserve input order.
            var sameMinute = new[]
            {
                new ScanEvent("M1", "a", "FIRST", 10),
                new ScanEvent("M2", "a", "SECOND", 10)
            };
            var r3 = CurlingTimerCustody.Evaluate(Pallets, new[] { new ManifestEntry("a", "FIRST") }, sameMinute);
            Assert.AreEqual("M1,M2", string.Join(",", r3.Report.Mismatched[0].Scans.Select(s => s.EventId)));
        }

        [Test]
        public void ChecksCargoFitBeforeValidation()
        {
            var unknownNull = CurlingTimerCustody.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(CurlingTimerCustody.Outcome.CargoBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Report);
            Assert.IsNull(unknownNull.Error);

            var unknownFlag = CurlingTimerCustody.Evaluate((CargoFit.Feature)999, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(CurlingTimerCustody.Outcome.CargoBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Report);

            var incompatible = CurlingTimerCustody.Evaluate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(CurlingTimerCustody.Outcome.CargoBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Report);

            var combined = CurlingTimerCustody.Evaluate(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                new[] { new ManifestEntry("K-1", "S-1") },
                new[] { new ScanEvent("E1", "K-1", "S-1", 1) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, combined.Fit);
            Assert.AreEqual(CurlingTimerCustody.Outcome.Clean, combined.Status);
        }

        [Test]
        public void RejectsInvalidDataWithDistinctOutcome()
        {
            var validManifest = new[] { new ManifestEntry("K-1", "S-1") };
            var validScans = new[] { new ScanEvent("E-1", "K-1", "S-1", 0) };

            var cases = new[]
            {
                CurlingTimerCustody.Evaluate(Pallets, null, validScans),
                CurlingTimerCustody.Evaluate(Pallets, validManifest, null),
                CurlingTimerCustody.Evaluate(Pallets, new[] { new ManifestEntry(" ", "S-1") }, validScans),
                CurlingTimerCustody.Evaluate(Pallets, new[] { new ManifestEntry("K-1", "") }, validScans),
                CurlingTimerCustody.Evaluate(Pallets, new[] { new ManifestEntry("K-1", "A"), new ManifestEntry("K-1", "B") }, validScans),
                CurlingTimerCustody.Evaluate(Pallets, validManifest, new[] { new ScanEvent(null, "K-1", "S-1", 0) }),
                CurlingTimerCustody.Evaluate(Pallets, validManifest, new[] { new ScanEvent("E-1", " ", "S-1", 0) }),
                CurlingTimerCustody.Evaluate(Pallets, validManifest, new[] { new ScanEvent("E-1", "K-1", "\t", 0) }),
                CurlingTimerCustody.Evaluate(Pallets, validManifest, new[] { new ScanEvent("E-1", "K-1", "S-1", -1) }),
                CurlingTimerCustody.Evaluate(Pallets, validManifest, new[] { new ScanEvent("E-1", "K-1", "S-1", 0), new ScanEvent("E-1", "K-1", "S-1", 1) })
            };

            foreach (var c in cases)
            {
                Assert.AreEqual(CargoFit.Verdict.Compatible, c.Fit);
                Assert.AreEqual(CurlingTimerCustody.Outcome.InvalidData, c.Status);
                Assert.IsNull(c.Report);
                Assert.IsFalse(string.IsNullOrWhiteSpace(c.Error));
            }
        }

        [Test]
        public void HandlesCaseSensitiveOrdinalIdsAndMaxMinute()
        {
            var manifest = new[]
            {
                new ManifestEntry("k1", "s1"),
                new ManifestEntry("K1", "S1")
            };
            var scans = new[]
            {
                new ScanEvent("e1", "k1", "S1", long.MaxValue),
                new ScanEvent("e2", "K1", "S1", 0)
            };

            var result = CurlingTimerCustody.Evaluate(Pallets, manifest, scans);

            Assert.AreEqual(CurlingTimerCustody.Outcome.Discrepancy, result.Status);
            Assert.AreEqual(1, result.Report.Matched.Count);
            Assert.AreEqual("K1", result.Report.Matched[0].KitId);
            Assert.AreEqual(1, result.Report.Mismatched.Count);
            Assert.AreEqual("k1", result.Report.Mismatched[0].KitId);
            Assert.AreEqual(long.MaxValue, result.Report.Mismatched[0].Scans[0].Minute);
        }
    }
}
