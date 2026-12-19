using System;
using System.Collections;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PotteryRunAccess;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional pottery kiln run IDs and stop plans.
    public class B9506Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalMixedRows_ReportsNearestLaterStopBlockerAndPreservesOrder()
        {
            var plan = new[] { "STOP-A", "STOP-B", "STOP-C" };
            var rows = new[]
            {
                new Row("ROW-L", new[]
                {
                    new Rack("R1", "STOP-C"),
                    new Rack("R2", "STOP-B"),
                    new Rack("R3", "STOP-A"),
                    new Rack("R4", "STOP-A"),
                    new Rack("R5", "STOP-B")
                }),
                new Row("ROW-R", new[]
                {
                    new Rack("R6", "STOP-A"),
                    new Rack("R7", "STOP-A"),
                    new Rack("R8", "STOP-B"),
                    new Rack("R9", "STOP-C")
                })
            };

            var (fit, report) = Evaluate(Pallets, plan, rows);

            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.IsNotNull(report);
            Assert.AreEqual(Outcome.Blocked, report.Status);
            Assert.IsFalse(report.IsAccessible);
            Assert.IsNull(report.Error);
            Assert.AreEqual(0, report.MissingStops.Count);
            Assert.AreEqual(9, report.TotalRackCount);
            Assert.AreEqual(4, report.BlockedRackCount);
            CollectionAssert.AreEqual(new[] { "R2", "R3", "R4", "R5" }, report.BlockedRackIds);
            Assert.AreEqual(2, report.Rows.Count);

            var left = report.Rows[0];
            Assert.AreEqual("ROW-L", left.RowId);
            Assert.AreEqual(4, left.BlockedCount);
            Assert.IsTrue(left.HasBlockers);
            Assert.AreEqual(5, left.Racks.Count);

            AssertRack(left.Racks[0], "R1", "STOP-C", 0, 2, null, null, null, null);
            AssertRack(left.Racks[1], "R2", "STOP-B", 1, 1, "R1", "STOP-C", 0, 2);
            AssertRack(left.Racks[2], "R3", "STOP-A", 2, 0, "R2", "STOP-B", 1, 1);
            AssertRack(left.Racks[3], "R4", "STOP-A", 3, 0, "R2", "STOP-B", 1, 1);
            AssertRack(left.Racks[4], "R5", "STOP-B", 4, 1, "R1", "STOP-C", 0, 2);

            var right = report.Rows[1];
            Assert.AreEqual("ROW-R", right.RowId);
            Assert.AreEqual(0, right.BlockedCount);
            Assert.IsFalse(right.HasBlockers);
            Assert.AreEqual(4, right.Racks.Count);

            AssertRack(right.Racks[0], "R6", "STOP-A", 0, 0, null, null, null, null);
            AssertRack(right.Racks[1], "R7", "STOP-A", 1, 0, null, null, null, null);
            AssertRack(right.Racks[2], "R8", "STOP-B", 2, 1, null, null, null, null);
            AssertRack(right.Racks[3], "R9", "STOP-C", 3, 2, null, null, null, null);
        }

        [Test]
        public void SameStopAndEarlierStopBoundary_NeverBlockAndRowsAreIndependent()
        {
            var plan = new[] { "STOP-A", "STOP-B", "STOP-C" };
            var rows = new[]
            {
                new Row("ROW-SAME", new[]
                {
                    new Rack("S1", "STOP-A"),
                    new Rack("S2", "STOP-A"),
                    new Rack("S3", "STOP-B"),
                    new Rack("S4", "STOP-B")
                }),
                new Row("ROW-NEAREST", new[]
                {
                    new Rack("N1", "STOP-B"),
                    new Rack("N2", "STOP-C"),
                    new Rack("N3", "STOP-A"),
                    new Rack("N4", "STOP-C")
                }),
                new Row("ROW-EMPTY", Array.Empty<Rack>())
            };

            var (fit, report) = Evaluate(Pallets, plan, rows);

            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Blocked, report.Status);
            Assert.AreEqual(1, report.BlockedRackCount);
            CollectionAssert.AreEqual(new[] { "N3" }, report.BlockedRackIds);

            Assert.IsFalse(report.Rows[0].HasBlockers);
            AssertRack(report.Rows[1].Racks[0], "N1", "STOP-B", 0, 1, null, null, null, null);
            AssertRack(report.Rows[1].Racks[1], "N2", "STOP-C", 1, 2, null, null, null, null);
            AssertRack(report.Rows[1].Racks[2], "N3", "STOP-A", 2, 0, "N2", "STOP-C", 1, 2);
            AssertRack(report.Rows[1].Racks[3], "N4", "STOP-C", 3, 2, null, null, null, null);
            Assert.AreEqual(0, report.Rows[2].Racks.Count);
            Assert.IsFalse(report.Rows[2].HasBlockers);

            // Empty load and empty plan are accessible, and stops without racks are allowed.
            var (emptyFit, emptyReport) = Evaluate(Pallets, Array.Empty<string>(), Array.Empty<Row>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, emptyFit);
            Assert.AreEqual(Outcome.Accessible, emptyReport.Status);
            Assert.IsTrue(emptyReport.IsAccessible);
            Assert.AreEqual(0, emptyReport.TotalRackCount);
            Assert.AreEqual(0, emptyReport.BlockedRackCount);
        }

        [Test]
        public void CargoFitVerdicts_GateBeforeValidation()
        {
            var unknown = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Evaluation);

            var unknownFlag = Evaluate((CargoFit.Feature)128, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.IsNull(unknownFlag.Evaluation);

            var incompatibleNone = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Fit);
            Assert.IsNull(incompatibleNone.Evaluation);

            var incompatibleOther = Evaluate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleOther.Fit);
            Assert.IsNull(incompatibleOther.Evaluation);

            var compatibleExtra = Evaluate(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                new[] { "STOP-A" },
                new[] { new Row("ROW-1", new[] { new Rack("R1", "STOP-A") }) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Fit);
            Assert.IsNotNull(compatibleExtra.Evaluation);
            Assert.AreEqual(Outcome.Accessible, compatibleExtra.Evaluation.Status);
        }

        [Test]
        public void InvalidData_IsRejectedForNullsWhitespaceDuplicatesAndOverflow()
        {
            var validPlan = new[] { "STOP-A", "STOP-B" };
            var validRows = new[] { new Row("ROW-1", new[] { new Rack("R1", "STOP-A") }) };

            AssertInvalid(Evaluate(Pallets, null, validRows), "unload_plan_null");
            AssertInvalid(Evaluate(Pallets, validPlan, null), "rows_null");
            AssertInvalid(Evaluate(Pallets, new[] { "" }, validRows), "invalid_stop_id");
            AssertInvalid(Evaluate(Pallets, new[] { "   " }, validRows), "invalid_stop_id");
            AssertInvalid(Evaluate(Pallets, new[] { " STOP-A" }, validRows), "invalid_stop_id");
            AssertInvalid(Evaluate(Pallets, new[] { "STOP-A " }, validRows), "invalid_stop_id");
            AssertInvalid(Evaluate(Pallets, new[] { "STOP-A", "STOP-A" }, validRows), "duplicate_stop_id");
            AssertInvalid(Evaluate(Pallets, validPlan, new[] { default(Row) }), "invalid_row_id");
            AssertInvalid(Evaluate(Pallets, validPlan, new[] { new Row(" ", Array.Empty<Rack>()) }), "invalid_row_id");
            AssertInvalid(Evaluate(Pallets, validPlan, new[] { new Row("ROW-1", null) }), "row_racks_null");
            AssertInvalid(
                Evaluate(Pallets, validPlan, new[]
                {
                    new Row("ROW-1", Array.Empty<Rack>()),
                    new Row("ROW-1", Array.Empty<Rack>())
                }),
                "duplicate_row_id");
            AssertInvalid(
                Evaluate(Pallets, validPlan, new[]
                {
                    new Row("ROW-1", new[] { default(Rack) })
                }),
                "invalid_rack_id");
            AssertInvalid(
                Evaluate(Pallets, validPlan, new[]
                {
                    new Row("ROW-1", new[] { new Rack("R1", " STOP-A") })
                }),
                "invalid_rack_stop_id");
            AssertInvalid(
                Evaluate(Pallets, validPlan, new[]
                {
                    new Row("ROW-1", new[] { new Rack("R1", "STOP-A"), new Rack("R1", "STOP-B") })
                }),
                "duplicate_rack_id");
            AssertInvalid(
                Evaluate(Pallets, validPlan, new[]
                {
                    new Row("ROW-1", new[] { new Rack("R1", "STOP-A") }),
                    new Row("ROW-2", new[] { new Rack("R1", "STOP-B") })
                }),
                "duplicate_rack_id");

            // Structural error in a later row takes precedence over missing stop reference in an earlier row.
            AssertInvalid(
                Evaluate(Pallets, validPlan, new[]
                {
                    new Row("ROW-1", new[] { new Rack("R1", "STOP-MISSING") }),
                    new Row("ROW-2", new[] { new Rack("R1", "STOP-A") })
                }),
                "duplicate_rack_id");

            // Negative count and integer overflow checks without allocating large arrays.
            AssertInvalid(
                Evaluate(Pallets, validPlan, new[]
                {
                    new Row("ROW-NEG", new StubCountRackList(-1))
                }),
                "row_racks_count_negative");
            AssertInvalid(
                Evaluate(Pallets, validPlan, new[]
                {
                    new Row("ROW-1", new[] { new Rack("R1", "STOP-A") }),
                    new Row("ROW-OVF", new StubCountRackList(int.MaxValue))
                }),
                "rack_count_overflow");
        }

        [Test]
        public void Infeasible_WhenRackReferencesUnknownStop_ListsMissingStopsOrdinal()
        {
            var plan = new[] { "STOP-A", "STOP-B" };
            var rows = new[]
            {
                new Row("ROW-1", new[]
                {
                    new Rack("R1", "STOP-Z"),
                    new Rack("R2", "stop-a"),
                    new Rack("R3", "STOP-M"),
                    new Rack("R4", "STOP-Z")
                })
            };

            var (fit, report) = Evaluate(Pallets, plan, rows);

            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.IsNotNull(report);
            Assert.AreEqual(Outcome.Infeasible, report.Status);
            Assert.IsFalse(report.IsAccessible);
            Assert.AreEqual("stop_not_in_plan", report.Error);
            CollectionAssert.AreEqual(new[] { "STOP-M", "STOP-Z", "stop-a" }, report.MissingStops);
            Assert.AreEqual(0, report.Rows.Count);
            Assert.AreEqual(0, report.BlockedRackIds.Count);
            Assert.AreEqual(4, report.TotalRackCount);
            Assert.AreEqual(0, report.BlockedRackCount);

            var (_, emptyPlanReport) = Evaluate(
                Pallets,
                Array.Empty<string>(),
                new[] { new Row("ROW-1", new[] { new Rack("R1", "STOP-A") }) });
            Assert.AreEqual(Outcome.Infeasible, emptyPlanReport.Status);
            CollectionAssert.AreEqual(new[] { "STOP-A" }, emptyPlanReport.MissingStops);
        }

        [Test]
        public void DeterministicAcrossRepeatedCalls_AndMatchesReferenceScan()
        {
            var rng = new Random(9506);
            for (int trial = 0; trial < 100; trial++)
            {
                int stopCount = rng.Next(1, 8);
                var plan = new string[stopCount];
                var orderMap = new Dictionary<string, int>(StringComparer.Ordinal);
                for (int s = 0; s < stopCount; s++)
                {
                    plan[s] = "S" + s;
                    orderMap[plan[s]] = s;
                }

                int rowCount = rng.Next(0, 4);
                var rows = new Row[rowCount];
                int nextRackId = 0;
                for (int r = 0; r < rowCount; r++)
                {
                    int len = rng.Next(0, 12);
                    var racks = new Rack[len];
                    for (int i = 0; i < len; i++)
                        racks[i] = new Rack("K" + nextRackId++, plan[rng.Next(stopCount)]);
                    rows[r] = new Row("L" + r, racks);
                }

                var (_, first) = Evaluate(Pallets, plan, rows);
                var (_, second) = Evaluate(Pallets, plan, rows);

                Assert.AreEqual(first.Status, second.Status);
                Assert.AreEqual(first.BlockedRackCount, second.BlockedRackCount);
                CollectionAssert.AreEqual(first.BlockedRackIds, second.BlockedRackIds);

                for (int r = 0; r < rowCount; r++)
                {
                    var racks = rows[r].RacksFromDoor;
                    for (int i = 0; i < racks.Count; i++)
                    {
                        int curOrder = orderMap[racks[i].StopId];
                        string expectedBlocker = null;
                        for (int j = i - 1; j >= 0; j--)
                        {
                            if (orderMap[racks[j].StopId] > curOrder)
                            {
                                expectedBlocker = racks[j].Id;
                                break;
                            }
                        }

                        Assert.AreEqual(expectedBlocker, first.Rows[r].Racks[i].NearestBlockerId);
                        Assert.AreEqual(expectedBlocker, second.Rows[r].Racks[i].NearestBlockerId);
                    }
                }
            }
        }

        [Test]
        public void DoesNotMutateInputs_AndReturnsReadOnlySnapshots()
        {
            var plan = new List<string> { "STOP-A", "STOP-B", "STOP-C" };
            var leftRacks = new List<Rack>
            {
                new Rack("r1", "STOP-C"),
                new Rack("R1", "STOP-A")
            };
            var rows = new List<Row> { new Row("ROW-1", leftRacks) };

            var (fit, report) = Evaluate(Pallets, plan, rows);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Blocked, report.Status);
            AssertRack(report.Rows[0].Racks[1], "R1", "STOP-A", 1, 0, "r1", "STOP-C", 0, 2);

            // Mutate inputs after evaluation and verify the returned report stays intact.
            plan.Reverse();
            leftRacks.Clear();
            rows.Clear();

            Assert.AreEqual(1, report.Rows.Count);
            Assert.AreEqual(2, report.Rows[0].Racks.Count);
            Assert.AreEqual("r1", report.Rows[0].Racks[1].NearestBlockerId);
            CollectionAssert.AreEqual(new[] { "R1" }, report.BlockedRackIds);

            Assert.Throws<NotSupportedException>(() => ((IList<RowReport>)report.Rows).Clear());
            Assert.Throws<NotSupportedException>(() => ((IList<RackStatus>)report.Rows[0].Racks).Clear());
            Assert.Throws<NotSupportedException>(() => ((IList<string>)report.BlockedRackIds).Add("X"));
            Assert.Throws<NotSupportedException>(() => ((IList<string>)report.MissingStops).Add("Y"));
        }

        private static void AssertInvalid((CargoFit.Verdict Fit, Report Evaluation) result, string expectedError)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.IsNotNull(result.Evaluation);
            Assert.AreEqual(Outcome.InvalidData, result.Evaluation.Status);
            Assert.AreEqual(expectedError, result.Evaluation.Error);
            Assert.AreEqual(0, result.Evaluation.Rows.Count);
            Assert.AreEqual(0, result.Evaluation.BlockedRackIds.Count);
        }

        private static void AssertRack(
            RackStatus actual,
            string rackId,
            string stopId,
            int depthIndex,
            int stopOrderIndex,
            string blockerId,
            string blockerStopId,
            int? blockerDepthIndex,
            int? blockerStopOrderIndex)
        {
            Assert.AreEqual(rackId, actual.RackId);
            Assert.AreEqual(stopId, actual.StopId);
            Assert.AreEqual(depthIndex, actual.DepthIndex);
            Assert.AreEqual(stopOrderIndex, actual.StopOrderIndex);
            Assert.AreEqual(blockerId != null, actual.IsBlocked);
            Assert.AreEqual(blockerId, actual.NearestBlockerId);
            Assert.AreEqual(blockerStopId, actual.NearestBlockerStopId);
            Assert.AreEqual(blockerDepthIndex, actual.NearestBlockerDepthIndex);
            Assert.AreEqual(blockerStopOrderIndex, actual.NearestBlockerStopOrderIndex);
        }

        private sealed class StubCountRackList : IReadOnlyList<Rack>
        {
            public int Count { get; }

            public StubCountRackList(int count) => Count = count;

            public Rack this[int index] => throw new InvalidOperationException("Indexer must not be called.");

            public IEnumerator<Rack> GetEnumerator() => throw new InvalidOperationException("Enumerator must not be called.");

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }
}
