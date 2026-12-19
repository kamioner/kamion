using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Receipt = Game.Gameplay.DairyHaulReceipt;
using ManifestLine = Game.Gameplay.DairyHaulReceipt.ManifestLine;
using ScanEntry = Game.Gameplay.DairyHaulReceipt.ScanEntry;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie dairy scenario data (WORKING_VALUE).
    public sealed class B8713Tests
    {
        private const CargoFit.Feature Required =
            CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        [Test]
        public void TypicalReconciliationSeparatesShortageSurplusForeignAndMatches()
        {
            var manifest = new[]
            {
                new ManifestLine("LOT-B", 20),
                new ManifestLine("LOT-A", 10),
                new ManifestLine("LOT-C", 8),
                new ManifestLine("LOT-D", 5),
                new ManifestLine("lot-a", 6)
            };

            // Intentionally interleaved across lots to verify event order vs ordinal lot sorting.
            var scans = new[]
            {
                new ScanEntry("S-05", "LOT-B", 12),
                new ScanEntry("S-01", "LOT-X", 3),
                new ScanEntry("S-09", "LOT-A", 4),
                new ScanEntry("S-02", "LOT-C", 6),
                new ScanEntry("S-07", "LOT-B", 8),
                new ScanEntry("S-04", "LOT-A", 3),
                new ScanEntry("S-11", "LOT-X", 2),
                new ScanEntry("S-03", "LOT-C", 5),
                new ScanEntry("S-08", "lot-a", 2),
                new ScanEntry("S-06", "LOT-Y", 4)
            };

            var result = Receipt.Reconcile(Required, manifest, scans);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(Receipt.Outcome.Discrepancy, result.Status);
            Assert.IsNull(result.Diagnostic);
            Assert.IsNotNull(result.Summary);

            var s = result.Summary;
            Assert.AreEqual(49L, s.TotalManifestCartons);
            Assert.AreEqual(40L, s.TotalScannedManifestCartons);
            Assert.AreEqual(49L, s.TotalScannedCartons);
            Assert.AreEqual(12L, s.TotalShortageCartons);
            Assert.AreEqual(3L, s.TotalSurplusCartons);
            Assert.AreEqual(9L, s.TotalForeignCartons);

            Assert.AreEqual(
                new[] { "S-05", "S-01", "S-09", "S-02", "S-07", "S-04", "S-11", "S-03", "S-08", "S-06" },
                s.ProcessedScanIds.ToArray());

            // Shortages sorted by Ordinal lot ID: LOT-A, LOT-D, lot-a.
            Assert.AreEqual(3, s.Shortages.Count);
            Assert.AreEqual("LOT-A", s.Shortages[0].LotId);
            Assert.AreEqual(10L, s.Shortages[0].ExpectedCartons);
            Assert.AreEqual(7L, s.Shortages[0].ScannedCartons);
            Assert.AreEqual(3L, s.Shortages[0].DifferenceCartons);
            Assert.AreEqual(new[] { "S-09", "S-04" }, s.Shortages[0].ScanIds.ToArray());

            Assert.AreEqual("LOT-D", s.Shortages[1].LotId);
            Assert.AreEqual(5L, s.Shortages[1].ExpectedCartons);
            Assert.AreEqual(0L, s.Shortages[1].ScannedCartons);
            Assert.AreEqual(5L, s.Shortages[1].DifferenceCartons);
            Assert.AreEqual(0, s.Shortages[1].ScanIds.Count);

            Assert.AreEqual("lot-a", s.Shortages[2].LotId);
            Assert.AreEqual(6L, s.Shortages[2].ExpectedCartons);
            Assert.AreEqual(2L, s.Shortages[2].ScannedCartons);
            Assert.AreEqual(4L, s.Shortages[2].DifferenceCartons);
            Assert.AreEqual(new[] { "S-08" }, s.Shortages[2].ScanIds.ToArray());

            // Surpluses: LOT-C (expected 8, scanned 6 + 5 = 11, diff 3).
            Assert.AreEqual(1, s.Surpluses.Count);
            Assert.AreEqual("LOT-C", s.Surpluses[0].LotId);
            Assert.AreEqual(8L, s.Surpluses[0].ExpectedCartons);
            Assert.AreEqual(11L, s.Surpluses[0].ScannedCartons);
            Assert.AreEqual(3L, s.Surpluses[0].DifferenceCartons);
            Assert.AreEqual(new[] { "S-02", "S-03" }, s.Surpluses[0].ScanIds.ToArray());

            // Foreign lots sorted by Ordinal lot ID: LOT-X, LOT-Y.
            Assert.AreEqual(2, s.ForeignLots.Count);
            Assert.AreEqual("LOT-X", s.ForeignLots[0].LotId);
            Assert.AreEqual(5L, s.ForeignLots[0].ScannedCartons);
            Assert.AreEqual(new[] { "S-01", "S-11" }, s.ForeignLots[0].ScanIds.ToArray());

            Assert.AreEqual("LOT-Y", s.ForeignLots[1].LotId);
            Assert.AreEqual(4L, s.ForeignLots[1].ScannedCartons);
            Assert.AreEqual(new[] { "S-06" }, s.ForeignLots[1].ScanIds.ToArray());

            // Exact match: LOT-B (12 + 8 = 20).
            Assert.AreEqual(1, s.MatchedLots.Count);
            Assert.AreEqual("LOT-B", s.MatchedLots[0].LotId);
            Assert.AreEqual(20L, s.MatchedLots[0].Cartons);
            Assert.AreEqual(new[] { "S-05", "S-07" }, s.MatchedLots[0].ScanIds.ToArray());
        }

        [Test]
        public void ForeignLotDoesNotOffsetEqualShortage()
        {
            var manifest = new[] { new ManifestLine("LOT-M1", 12) };
            var scans = new[]
            {
                new ScanEntry("SC-1", "LOT-M1", 7),
                new ScanEntry("SC-2", "LOT-F9", 5)
            };

            var result = Receipt.Reconcile(Required, manifest, scans);

            Assert.AreEqual(Receipt.Outcome.Discrepancy, result.Status);
            Assert.IsNotNull(result.Summary);
            var s = result.Summary;
            Assert.AreEqual(12L, s.TotalManifestCartons);
            Assert.AreEqual(12L, s.TotalScannedCartons);
            Assert.AreEqual(7L, s.TotalScannedManifestCartons);
            Assert.AreEqual(5L, s.TotalShortageCartons);
            Assert.AreEqual(0L, s.TotalSurplusCartons);
            Assert.AreEqual(5L, s.TotalForeignCartons);

            Assert.AreEqual(1, s.Shortages.Count);
            Assert.AreEqual("LOT-M1", s.Shortages[0].LotId);
            Assert.AreEqual(5L, s.Shortages[0].DifferenceCartons);

            Assert.AreEqual(0, s.Surpluses.Count);
            Assert.AreEqual(0, s.MatchedLots.Count);

            Assert.AreEqual(1, s.ForeignLots.Count);
            Assert.AreEqual("LOT-F9", s.ForeignLots[0].LotId);
            Assert.AreEqual(5L, s.ForeignLots[0].ScannedCartons);
        }

        [Test]
        public void ExactMatchAcrossMultipleScansReturnsMatched()
        {
            var manifest = new[]
            {
                new ManifestLine("MLEK-02", 15),
                new ManifestLine("MLEK-01", 9)
            };
            var scans = new[]
            {
                new ScanEntry("A2", "MLEK-02", 10),
                new ScanEntry("A1", "MLEK-01", 4),
                new ScanEntry("A3", "MLEK-02", 5),
                new ScanEntry("A4", "MLEK-01", 5)
            };

            var result = Receipt.Reconcile(Required, manifest, scans);

            Assert.AreEqual(Receipt.Outcome.Matched, result.Status);
            Assert.IsNotNull(result.Summary);
            var s = result.Summary;
            Assert.AreEqual(0, s.Shortages.Count);
            Assert.AreEqual(0, s.Surpluses.Count);
            Assert.AreEqual(0, s.ForeignLots.Count);
            Assert.AreEqual(2, s.MatchedLots.Count);
            Assert.AreEqual("MLEK-01", s.MatchedLots[0].LotId);
            Assert.AreEqual(new[] { "A1", "A4" }, s.MatchedLots[0].ScanIds.ToArray());
            Assert.AreEqual("MLEK-02", s.MatchedLots[1].LotId);
            Assert.AreEqual(new[] { "A2", "A3" }, s.MatchedLots[1].ScanIds.ToArray());
            Assert.AreEqual(24L, s.TotalManifestCartons);
            Assert.AreEqual(24L, s.TotalScannedCartons);
        }

        [Test]
        public void EmptyScansReportsEveryManifestLotAsShortage()
        {
            var manifest = new[]
            {
                new ManifestLine("Z-2", 4),
                new ManifestLine("A-1", 7)
            };

            var result = Receipt.Reconcile(Required, manifest, Array.Empty<ScanEntry>());

            Assert.AreEqual(Receipt.Outcome.Discrepancy, result.Status);
            var s = result.Summary;
            Assert.AreEqual(2, s.Shortages.Count);
            Assert.AreEqual("A-1", s.Shortages[0].LotId);
            Assert.AreEqual(7L, s.Shortages[0].DifferenceCartons);
            Assert.AreEqual("Z-2", s.Shortages[1].LotId);
            Assert.AreEqual(4L, s.Shortages[1].DifferenceCartons);
            Assert.AreEqual(11L, s.TotalShortageCartons);
            Assert.AreEqual(0L, s.TotalScannedCartons);
            Assert.AreEqual(0, s.ProcessedScanIds.Count);
        }

        [Test]
        public void CargoFitGateReturnsVerdictWithoutResult()
        {
            var manifest = new[] { new ManifestLine("LOT-1", 10) };
            var scans = new[] { new ScanEntry("S-1", "LOT-1", 10) };

            // Gate must execute before inspecting manifest or scans.
            var unknownNull = Receipt.Reconcile(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Receipt.Outcome.Unknown, unknownNull.Status);
            Assert.IsNull(unknownNull.Summary);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);

            var unknownBits = Receipt.Reconcile(Required | (CargoFit.Feature)16, manifest, scans);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.AreEqual(Receipt.Outcome.Unknown, unknownBits.Status);
            Assert.IsNull(unknownBits.Summary);
            Assert.AreEqual(0, unknownBits.MissingFeatures.Count);

            var none = Receipt.Reconcile(CargoFit.Feature.None, manifest, scans);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.Fit);
            Assert.AreEqual(Receipt.Outcome.Incompatible, none.Status);
            Assert.IsNull(none.Summary);
            Assert.AreEqual(new[] { CargoFit.Feature.Pallets, CargoFit.Feature.Refrigeration },
                none.MissingFeatures.ToArray());

            var palletsOnly = Receipt.Reconcile(CargoFit.Feature.Pallets, manifest, scans);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, palletsOnly.Fit);
            Assert.AreEqual(Receipt.Outcome.Incompatible, palletsOnly.Status);
            Assert.IsNull(palletsOnly.Summary);
            Assert.AreEqual(new[] { CargoFit.Feature.Refrigeration }, palletsOnly.MissingFeatures.ToArray());

            var reeferOnly = Receipt.Reconcile(CargoFit.Feature.Refrigeration, manifest, scans);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, reeferOnly.Fit);
            Assert.AreEqual(Receipt.Outcome.Incompatible, reeferOnly.Status);
            Assert.IsNull(reeferOnly.Summary);
            Assert.AreEqual(new[] { CargoFit.Feature.Pallets }, reeferOnly.MissingFeatures.ToArray());

            var superset = Receipt.Reconcile(Required | CargoFit.Feature.LooseBulk, manifest, scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, superset.Fit);
            Assert.AreEqual(Receipt.Outcome.Matched, superset.Status);
            Assert.IsNotNull(superset.Summary);
        }

        [Test]
        public void RejectsInvalidDataAndDuplicateScanIds()
        {
            var validManifest = new[] { new ManifestLine("LOT-1", 10) };
            var emptyScans = Array.Empty<ScanEntry>();

            AssertInvalid(Receipt.Reconcile(Required, null, emptyScans));
            AssertInvalid(Receipt.Reconcile(Required, Array.Empty<ManifestLine>(), emptyScans));
            AssertInvalid(Receipt.Reconcile(Required, validManifest, null));

            AssertInvalid(Receipt.Reconcile(Required, new[] { new ManifestLine(null, 5) }, emptyScans));
            AssertInvalid(Receipt.Reconcile(Required, new[] { new ManifestLine("  ", 5) }, emptyScans));
            AssertInvalid(Receipt.Reconcile(Required, new[] { new ManifestLine(" LOT-1", 5) }, emptyScans));
            AssertInvalid(Receipt.Reconcile(Required, new[] { new ManifestLine("LOT-1", 0) }, emptyScans));
            AssertInvalid(Receipt.Reconcile(Required, new[] { new ManifestLine("LOT-1", -3) }, emptyScans));
            AssertInvalid(Receipt.Reconcile(Required,
                new[] { new ManifestLine("LOT-1", 5), new ManifestLine("LOT-1", 6) }, emptyScans));

            AssertInvalid(Receipt.Reconcile(Required, validManifest,
                new[] { new ScanEntry(null, "LOT-1", 2) }));
            AssertInvalid(Receipt.Reconcile(Required, validManifest,
                new[] { new ScanEntry(" ", "LOT-1", 2) }));
            AssertInvalid(Receipt.Reconcile(Required, validManifest,
                new[] { new ScanEntry("S-1 ", "LOT-1", 2) }));
            AssertInvalid(Receipt.Reconcile(Required, validManifest,
                new[] { new ScanEntry("S-1", " ", 2) }));
            AssertInvalid(Receipt.Reconcile(Required, validManifest,
                new[] { new ScanEntry("S-1", "LOT-1 ", 2) }));
            AssertInvalid(Receipt.Reconcile(Required, validManifest,
                new[] { new ScanEntry("S-1", "LOT-1", 0) }));
            AssertInvalid(Receipt.Reconcile(Required, validManifest,
                new[] { new ScanEntry("S-1", "LOT-1", -1) }));

            // Repeated scan ID rejected both when identical and when payload differs.
            AssertInvalid(Receipt.Reconcile(Required, validManifest, new[]
            {
                new ScanEntry("DUP", "LOT-1", 4),
                new ScanEntry("DUP", "LOT-1", 4)
            }));
            AssertInvalid(Receipt.Reconcile(Required, validManifest, new[]
            {
                new ScanEntry("DUP", "LOT-1", 4),
                new ScanEntry("DUP", "LOT-2", 6)
            }));

            // Duplicate ID takes precedence over overflow occurring earlier in the scan list.
            AssertInvalid(Receipt.Reconcile(Required, validManifest, new[]
            {
                new ScanEntry("A", "LOT-1", long.MaxValue),
                new ScanEntry("B", "LOT-1", 1),
                new ScanEntry("A", "LOT-1", 1)
            }));
        }

        [Test]
        public void RejectsInt64OverflowWithoutPartialResult()
        {
            var manifestOverflow = Receipt.Reconcile(
                Required,
                new[]
                {
                    new ManifestLine("M-1", long.MaxValue),
                    new ManifestLine("M-2", 1)
                },
                Array.Empty<ScanEntry>());
            Assert.AreEqual(Receipt.Outcome.Overflow, manifestOverflow.Status);
            Assert.IsNull(manifestOverflow.Summary);
            Assert.IsNotEmpty(manifestOverflow.Diagnostic);

            var lotScanOverflow = Receipt.Reconcile(
                Required,
                new[] { new ManifestLine("M-1", 10) },
                new[]
                {
                    new ScanEntry("S-1", "M-1", long.MaxValue),
                    new ScanEntry("S-2", "M-1", 1)
                });
            Assert.AreEqual(Receipt.Outcome.Overflow, lotScanOverflow.Status);
            Assert.IsNull(lotScanOverflow.Summary);
            Assert.IsNotEmpty(lotScanOverflow.Diagnostic);

            var totalScanOverflow = Receipt.Reconcile(
                Required,
                new[] { new ManifestLine("M-1", 1) },
                new[]
                {
                    new ScanEntry("S-1", "M-1", long.MaxValue),
                    new ScanEntry("S-2", "F-1", 1)
                });
            Assert.AreEqual(Receipt.Outcome.Overflow, totalScanOverflow.Status);
            Assert.IsNull(totalScanOverflow.Summary);
            Assert.IsNotEmpty(totalScanOverflow.Diagnostic);

            // Largest valid surplus does not overflow.
            var maxSurplus = Receipt.Reconcile(
                Required,
                new[] { new ManifestLine("M-1", 1) },
                new[] { new ScanEntry("S-1", "M-1", long.MaxValue) });
            Assert.AreEqual(Receipt.Outcome.Discrepancy, maxSurplus.Status);
            Assert.AreEqual(long.MaxValue - 1L, maxSurplus.Summary.Surpluses[0].DifferenceCartons);
            Assert.AreEqual(long.MaxValue - 1L, maxSurplus.Summary.TotalSurplusCartons);
        }

        [Test]
        public void RepeatCallIsDeterministicAndDoesNotMutateInputs()
        {
            var manifest = new[]
            {
                new ManifestLine("L2", 10),
                new ManifestLine("L1", 5)
            };
            var scans = new[]
            {
                new ScanEntry("E2", "L2", 6),
                new ScanEntry("E1", "L9", 4),
                new ScanEntry("E3", "L1", 5)
            };
            var manifestSnapshot = (ManifestLine[])manifest.Clone();
            var scansSnapshot = (ScanEntry[])scans.Clone();

            var first = Receipt.Reconcile(Required, manifest, scans);
            var second = Receipt.Reconcile(Required, manifest, scans);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Summary.TotalManifestCartons, second.Summary.TotalManifestCartons);
            Assert.AreEqual(first.Summary.TotalScannedCartons, second.Summary.TotalScannedCartons);
            Assert.AreEqual(first.Summary.TotalShortageCartons, second.Summary.TotalShortageCartons);
            Assert.AreEqual(first.Summary.TotalSurplusCartons, second.Summary.TotalSurplusCartons);
            Assert.AreEqual(first.Summary.TotalForeignCartons, second.Summary.TotalForeignCartons);
            Assert.IsTrue(first.Summary.ProcessedScanIds.SequenceEqual(second.Summary.ProcessedScanIds));
            Assert.AreEqual(first.Summary.Shortages[0].LotId, second.Summary.Shortages[0].LotId);
            Assert.AreEqual(first.Summary.Shortages[0].DifferenceCartons, second.Summary.Shortages[0].DifferenceCartons);
            Assert.AreEqual(first.Summary.ForeignLots[0].LotId, second.Summary.ForeignLots[0].LotId);
            Assert.AreEqual(first.Summary.ForeignLots[0].ScannedCartons, second.Summary.ForeignLots[0].ScannedCartons);
            Assert.AreEqual(first.Summary.MatchedLots[0].LotId, second.Summary.MatchedLots[0].LotId);

            CollectionAssert.AreEqual(manifestSnapshot, manifest);
            CollectionAssert.AreEqual(scansSnapshot, scans);
        }

        private static void AssertInvalid(Receipt.Result result)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Receipt.Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Summary);
            Assert.IsNotEmpty(result.Diagnostic);
        }
    }
}
