using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B9714Tests
    {
        [Test]
        public void TypicalSettlementReleasesReturnedAndRetainsUnreturned()
        {
            // Fictional scenario values (WORKING_VALUE), PLN amounts in grosze (D102).
            var manifest = new[]
            {
                new TableTennisTableBond.ManifestEntry("TBL-C", 25000L, 10.0),
                new TableTennisTableBond.ManifestEntry("TBL-A", 15000L, 0.0),
                new TableTennisTableBond.ManifestEntry("TBL-B", 30000L, 5.0),
                new TableTennisTableBond.ManifestEntry("TBL-D", 20000L, 12.0)
            };
            var returns = new[]
            {
                new TableTennisTableBond.ReturnEvent("RET-2", "TBL-C", 90.0),
                new TableTennisTableBond.ReturnEvent("RET-1", "TBL-A", 45.5),
                new TableTennisTableBond.ReturnEvent("RET-3", "TBL-D", 120.5)
            };

            var result = TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 120.0, manifest, returns);

            Assert.AreEqual(TableTennisTableBond.Status.Settled, result.Status);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitVerdict);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(120.0, result.SettlementAtMin);
            Assert.AreEqual(90000L, result.TotalBondGr);
            Assert.AreEqual(40000L, result.ReleasedGr);
            Assert.AreEqual(50000L, result.RetainedGr);
            Assert.IsTrue(result.SumPreserved);
            Assert.AreEqual(result.TotalBondGr, result.ReleasedGr + result.RetainedGr);

            Assert.AreEqual(4, result.Tables.Count);
            Assert.AreEqual("TBL-A", result.Tables[0].TableId);
            Assert.AreEqual(TableTennisTableBond.TableStatus.Released, result.Tables[0].Status);
            Assert.IsTrue(result.Tables[0].ReturnedInTime);
            Assert.AreEqual("RET-1", result.Tables[0].ReturnEventId);
            Assert.AreEqual(45.5, result.Tables[0].ReturnedAtMin.Value);
            Assert.AreEqual(15000L, result.Tables[0].ReleasedGr);
            Assert.AreEqual(0L, result.Tables[0].RetainedGr);

            Assert.AreEqual("TBL-B", result.Tables[1].TableId);
            Assert.AreEqual(TableTennisTableBond.TableStatus.Retained, result.Tables[1].Status);
            Assert.IsFalse(result.Tables[1].ReturnedInTime);
            Assert.IsNull(result.Tables[1].ReturnEventId);
            Assert.IsFalse(result.Tables[1].ReturnedAtMin.HasValue);
            Assert.AreEqual(0L, result.Tables[1].ReleasedGr);
            Assert.AreEqual(30000L, result.Tables[1].RetainedGr);

            Assert.AreEqual("TBL-C", result.Tables[2].TableId);
            Assert.AreEqual(TableTennisTableBond.TableStatus.Released, result.Tables[2].Status);
            Assert.AreEqual("RET-2", result.Tables[2].ReturnEventId);
            Assert.AreEqual(25000L, result.Tables[2].ReleasedGr);

            Assert.AreEqual("TBL-D", result.Tables[3].TableId);
            Assert.AreEqual(TableTennisTableBond.TableStatus.Retained, result.Tables[3].Status);
            Assert.IsFalse(result.Tables[3].ReturnedInTime);
            Assert.AreEqual(20000L, result.Tables[3].RetainedGr);

            Assert.AreEqual(2, result.AcceptedReturnEventIds.Count);
            Assert.AreEqual("RET-2", result.AcceptedReturnEventIds[0]);
            Assert.AreEqual("RET-1", result.AcceptedReturnEventIds[1]);
            Assert.AreEqual(1, result.LateReturnEventIds.Count);
            Assert.AreEqual("RET-3", result.LateReturnEventIds[0]);
        }

        [Test]
        public void ReturnExactlyAtSettlementReleasesBond()
        {
            var manifest = new[]
            {
                new TableTennisTableBond.ManifestEntry("TBL-1", 18500L, 30.0),
                new TableTennisTableBond.ManifestEntry("TBL-2", 18500L, 30.0)
            };
            var returns = new[]
            {
                new TableTennisTableBond.ReturnEvent("RET-EQ", "TBL-1", 120.0),
                new TableTennisTableBond.ReturnEvent("RET-AFTER", "TBL-2", 120.001)
            };

            var result = TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 120.0, manifest, returns);

            Assert.AreEqual(TableTennisTableBond.Status.Settled, result.Status);
            Assert.IsTrue(result.HasResult);
            Assert.IsTrue(result.SumPreserved);
            Assert.AreEqual(37000L, result.TotalBondGr);
            Assert.AreEqual(18500L, result.ReleasedGr);
            Assert.AreEqual(18500L, result.RetainedGr);
            Assert.AreEqual(TableTennisTableBond.TableStatus.Released, result.Tables[0].Status);
            Assert.AreEqual(120.0, result.Tables[0].ReturnedAtMin.Value);
            Assert.AreEqual(TableTennisTableBond.TableStatus.Retained, result.Tables[1].Status);
            Assert.AreEqual(1, result.AcceptedReturnEventIds.Count);
            Assert.AreEqual("RET-EQ", result.AcceptedReturnEventIds[0]);
            Assert.AreEqual(1, result.LateReturnEventIds.Count);
            Assert.AreEqual("RET-AFTER", result.LateReturnEventIds[0]);
        }

        [Test]
        public void DuplicateAndChronologicallyImpossibleEventsAreInfeasible()
        {
            var manifest = new[]
            {
                new TableTennisTableBond.ManifestEntry("TBL-1", 10000L, 10.0)
            };

            var dupInTime = TableTennisTableBond.Settle(
                CargoFit.Feature.Pallets,
                120.0,
                manifest,
                new[]
                {
                    new TableTennisTableBond.ReturnEvent("RET-1", "TBL-1", 50.0),
                    new TableTennisTableBond.ReturnEvent("RET-2", "TBL-1", 60.0)
                });
            Assert.AreEqual(TableTennisTableBond.Status.Infeasible, dupInTime.Status);
            Assert.IsFalse(dupInTime.HasResult);
            Assert.IsTrue(dupInTime.Reason.StartsWith("duplicate_return:", StringComparison.Ordinal));

            var dupWithLate = TableTennisTableBond.Settle(
                CargoFit.Feature.Pallets,
                120.0,
                manifest,
                new[]
                {
                    new TableTennisTableBond.ReturnEvent("RET-1", "TBL-1", 50.0),
                    new TableTennisTableBond.ReturnEvent("RET-2", "TBL-1", 150.0)
                });
            Assert.AreEqual(TableTennisTableBond.Status.Infeasible, dupWithLate.Status);
            Assert.IsFalse(dupWithLate.HasResult);

            var beforeIssue = TableTennisTableBond.Settle(
                CargoFit.Feature.Pallets,
                120.0,
                manifest,
                new[]
                {
                    new TableTennisTableBond.ReturnEvent("RET-EARLY", "TBL-1", 9.9)
                });
            Assert.AreEqual(TableTennisTableBond.Status.Infeasible, beforeIssue.Status);
            Assert.IsFalse(beforeIssue.HasResult);
            Assert.IsTrue(beforeIssue.Reason.StartsWith("return_before_issue:", StringComparison.Ordinal));

            var issuedAfterSettlement = TableTennisTableBond.Settle(
                CargoFit.Feature.Pallets,
                120.0,
                new[] { new TableTennisTableBond.ManifestEntry("TBL-LATE", 10000L, 121.0) },
                Array.Empty<TableTennisTableBond.ReturnEvent>());
            Assert.AreEqual(TableTennisTableBond.Status.Infeasible, issuedAfterSettlement.Status);
            Assert.IsFalse(issuedAfterSettlement.HasResult);
            Assert.IsTrue(issuedAfterSettlement.Reason.StartsWith("issue_after_settlement:", StringComparison.Ordinal));
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesRangesAndOverflow()
        {
            var validManifest = new[] { new TableTennisTableBond.ManifestEntry("TBL-1", 10000L, 0.0) };
            var emptyReturns = Array.Empty<TableTennisTableBond.ReturnEvent>();

            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0, null, emptyReturns).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0, validManifest, null).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, double.NaN, validManifest, emptyReturns).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, -0.5, validManifest, emptyReturns).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0,
                    new TableTennisTableBond.ManifestEntry[] { null }, emptyReturns).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0,
                    validManifest, new TableTennisTableBond.ReturnEvent[] { null }).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0,
                    new[] { new TableTennisTableBond.ManifestEntry(" TBL-1", 10000L, 0.0) }, emptyReturns).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0,
                    new[] { new TableTennisTableBond.ManifestEntry("TBL-1", 0L, 0.0) }, emptyReturns).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0,
                    new[] { new TableTennisTableBond.ManifestEntry("TBL-1", -100L, 0.0) }, emptyReturns).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0,
                    new[] { new TableTennisTableBond.ManifestEntry("TBL-1", 10000L, -1.0) }, emptyReturns).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0,
                    new[] { new TableTennisTableBond.ManifestEntry("TBL-1", 10000L, double.PositiveInfinity) }, emptyReturns).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0,
                    validManifest,
                    new[] { new TableTennisTableBond.ReturnEvent("   ", "TBL-1", 10.0) }).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0,
                    validManifest,
                    new[] { new TableTennisTableBond.ReturnEvent("RET-NEG", "TBL-1", -0.1) }).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0,
                    validManifest,
                    new[] { new TableTennisTableBond.ReturnEvent("RET-NAN", "TBL-1", double.NaN) }).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0,
                    new[]
                    {
                        new TableTennisTableBond.ManifestEntry("TBL-1", 10000L, 0.0),
                        new TableTennisTableBond.ManifestEntry("TBL-1", 12000L, 1.0)
                    }, emptyReturns).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0,
                    validManifest,
                    new[] { new TableTennisTableBond.ReturnEvent("RET-1", "TBL-UNKNOWN", 10.0) }).Status);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData,
                TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 60.0,
                    validManifest,
                    new[]
                    {
                        new TableTennisTableBond.ReturnEvent("RET-DUP", "TBL-1", 10.0),
                        new TableTennisTableBond.ReturnEvent("RET-DUP", "TBL-1", 20.0)
                    }).Status);

            var overflow = TableTennisTableBond.Settle(
                CargoFit.Feature.Pallets,
                60.0,
                new[]
                {
                    new TableTennisTableBond.ManifestEntry("TBL-1", long.MaxValue, 0.0),
                    new TableTennisTableBond.ManifestEntry("TBL-2", 1L, 0.0)
                },
                emptyReturns);
            Assert.AreEqual(TableTennisTableBond.Status.InvalidData, overflow.Status);
            Assert.IsFalse(overflow.HasResult);
            Assert.AreEqual("bond_total_overflow", overflow.Reason);
        }

        [Test]
        public void CargoFitVerdictsGateSettlement()
        {
            var unknownNull = TableTennisTableBond.Settle(null, double.NaN, null, null);
            Assert.AreEqual(TableTennisTableBond.Status.Unknown, unknownNull.Status);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitVerdict);
            Assert.IsFalse(unknownNull.HasResult);
            Assert.AreEqual(0, unknownNull.Tables.Count);

            var unknownFlag = TableTennisTableBond.Settle((CargoFit.Feature)8, 120.0, null, null);
            Assert.AreEqual(TableTennisTableBond.Status.Unknown, unknownFlag.Status);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitVerdict);
            Assert.IsFalse(unknownFlag.HasResult);

            var incompatibleNone = TableTennisTableBond.Settle(CargoFit.Feature.None, 120.0, null, null);
            Assert.AreEqual(TableTennisTableBond.Status.Incompatible, incompatibleNone.Status);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.FitVerdict);
            Assert.IsFalse(incompatibleNone.HasResult);
            Assert.AreEqual(1, incompatibleNone.MissingFeatures.Count);
            Assert.AreEqual(CargoFit.Feature.Pallets, incompatibleNone.MissingFeatures[0]);

            var incompatibleRefrig = TableTennisTableBond.Settle(CargoFit.Feature.Refrigeration, 120.0, null, null);
            Assert.AreEqual(TableTennisTableBond.Status.Incompatible, incompatibleRefrig.Status);
            Assert.AreEqual(CargoFit.Feature.Pallets, incompatibleRefrig.MissingFeatures[0]);

            var compatible = TableTennisTableBond.Settle(
                CargoFit.Feature.Pallets | CargoFit.Feature.LooseBulk,
                60.0,
                new[] { new TableTennisTableBond.ManifestEntry("TBL-1", 15000L, 0.0) },
                new[] { new TableTennisTableBond.ReturnEvent("RET-1", "TBL-1", 30.0) });
            Assert.AreEqual(TableTennisTableBond.Status.Settled, compatible.Status);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.FitVerdict);
            Assert.IsTrue(compatible.SumPreserved);
            Assert.AreEqual(15000L, compatible.ReleasedGr);
        }

        [Test]
        public void RepeatsWithoutMutatingInputAndPreservesEventOrder()
        {
            var manifest = new[]
            {
                new TableTennisTableBond.ManifestEntry("TBL-B", 22000L, 5.0),
                new TableTennisTableBond.ManifestEntry("TBL-A", 14000L, 5.0)
            };
            var returns = new[]
            {
                new TableTennisTableBond.ReturnEvent("RET-B", "TBL-B", 60.0),
                new TableTennisTableBond.ReturnEvent("RET-A", "TBL-A", 60.0)
            };

            var first = TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 120.0, manifest, returns);
            var second = TableTennisTableBond.Settle(CargoFit.Feature.Pallets, 120.0, manifest, returns);

            Assert.AreEqual("TBL-B", manifest[0].TableId);
            Assert.AreEqual("TBL-A", manifest[1].TableId);
            Assert.AreEqual("RET-B", returns[0].EventId);
            Assert.AreEqual("RET-A", returns[1].EventId);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.TotalBondGr, second.TotalBondGr);
            Assert.AreEqual(first.ReleasedGr, second.ReleasedGr);
            Assert.AreEqual(first.RetainedGr, second.RetainedGr);
            Assert.AreEqual("TBL-A", first.Tables[0].TableId);
            Assert.AreEqual("TBL-B", second.Tables[1].TableId);
            Assert.AreEqual("RET-B", first.AcceptedReturnEventIds[0]);
            Assert.AreEqual("RET-A", second.AcceptedReturnEventIds[1]);
        }

        [Test]
        public void EmptyManifestSettlesCleanlyAndRejectsStrayReturn()
        {
            var empty = TableTennisTableBond.Settle(
                CargoFit.Feature.Pallets,
                0.0,
                Array.Empty<TableTennisTableBond.ManifestEntry>(),
                Array.Empty<TableTennisTableBond.ReturnEvent>());

            Assert.AreEqual(TableTennisTableBond.Status.Settled, empty.Status);
            Assert.IsTrue(empty.HasResult);
            Assert.IsTrue(empty.SumPreserved);
            Assert.AreEqual(0L, empty.TotalBondGr);
            Assert.AreEqual(0L, empty.ReleasedGr);
            Assert.AreEqual(0L, empty.RetainedGr);
            Assert.AreEqual(0, empty.Tables.Count);

            var stray = TableTennisTableBond.Settle(
                CargoFit.Feature.Pallets,
                60.0,
                Array.Empty<TableTennisTableBond.ManifestEntry>(),
                new[] { new TableTennisTableBond.ReturnEvent("RET-STRAY", "TBL-GHOST", 10.0) });

            Assert.AreEqual(TableTennisTableBond.Status.InvalidData, stray.Status);
            Assert.IsFalse(stray.HasResult);
            Assert.IsTrue(stray.Reason.StartsWith("unknown_table:", StringComparison.Ordinal));
        }
    }
}
