using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Pallet = Game.Gameplay.HandballRearUnload.Pallet;
using Row = Game.Gameplay.HandballRearUnload.Row;
using Status = Game.Gameplay.HandballRearUnload.Status;

namespace Game.Tests.EditMode
{
    // B-10111: fictional Podlasie handball tournament pallet manifest (WORKING_VALUE).
    // Rows are independent and listed from the trailer door inward; hall order is the stop order.
    public sealed class B10111Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Row[] TypicalRows() => new[]
        {
            new Row("R2", new[]
            {
                new Pallet("P-201", "HALA-C"),
                new Pallet("P-202", "HALA-A"),
                new Pallet("P-203", "HALA-B"),
                new Pallet("P-204", "HALA-A")
            }),
            new Row("R1", new[]
            {
                new Pallet("P-101", "HALA-A"),
                new Pallet("P-102", "HALA-B"),
                new Pallet("P-103", "HALA-C")
            })
        };

        private static string[] TypicalRoute() => new[]
        {
            "HALA-A",
            "HALA-C",
            "HALA-B"
        };

        private sealed class NegativeCountList<T> : IReadOnlyList<T>
        {
            public T this[int index] => throw new IndexOutOfRangeException();
            public int Count => -1;
            public IEnumerator<T> GetEnumerator() { yield break; }
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        [Test]
        public void TypicalMultiRowRouteCountsSharedObstacleOnceAndRestoresOrder()
        {
            var result = HandballRearUnload.Evaluate(Pallets, TypicalRows(), TypicalRoute());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.IsNull(result.ErrorCode);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(3, result.Stops.Count);
            Assert.AreEqual(3L, result.TotalTemporaryRemovals);
            Assert.AreEqual(2L, result.PeakTemporaryRemovals);
            Assert.AreEqual(7L, result.TotalDeliveredPallets);

            // Stop 0: HALA-A (P-201 blocks both P-202 and P-204; counted once).
            var stop0 = result.Stops[0];
            Assert.AreEqual(0, stop0.StopIndex);
            Assert.AreEqual("HALA-A", stop0.HallId);
            Assert.AreEqual(2L, stop0.TemporaryRemovalCount);
            Assert.AreEqual(3L, stop0.DeliveredCount);
            CollectionAssert.AreEqual(new[] { "P-201", "P-203" }, stop0.TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "P-101", "P-202", "P-204" }, stop0.DeliveredPalletIds);
            Assert.AreEqual(2, stop0.Rows.Count);
            Assert.AreEqual("R1", stop0.Rows[0].RowId);
            Assert.AreEqual(0, stop0.Rows[0].TemporarilyRemovedPalletIds.Count);
            CollectionAssert.AreEqual(new[] { "P-101" }, stop0.Rows[0].DeliveredPalletIds);
            CollectionAssert.AreEqual(new[] { "P-102", "P-103" }, stop0.Rows[0].RemainingPalletIds);
            Assert.AreEqual("R2", stop0.Rows[1].RowId);
            CollectionAssert.AreEqual(new[] { "P-201", "P-203" }, stop0.Rows[1].TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "P-202", "P-204" }, stop0.Rows[1].DeliveredPalletIds);
            CollectionAssert.AreEqual(new[] { "P-201", "P-203" }, stop0.Rows[1].RemainingPalletIds);

            // Stop 1: HALA-C (P-201 is now at door in R2; P-102 blocks P-103 in R1).
            var stop1 = result.Stops[1];
            Assert.AreEqual(1, stop1.StopIndex);
            Assert.AreEqual("HALA-C", stop1.HallId);
            Assert.AreEqual(1L, stop1.TemporaryRemovalCount);
            Assert.AreEqual(2L, stop1.DeliveredCount);
            CollectionAssert.AreEqual(new[] { "P-102" }, stop1.TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "P-103", "P-201" }, stop1.DeliveredPalletIds);
            CollectionAssert.AreEqual(new[] { "P-102" }, stop1.Rows[0].TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "P-103" }, stop1.Rows[0].DeliveredPalletIds);
            CollectionAssert.AreEqual(new[] { "P-102" }, stop1.Rows[0].RemainingPalletIds);
            Assert.AreEqual(0, stop1.Rows[1].TemporarilyRemovedPalletIds.Count);
            CollectionAssert.AreEqual(new[] { "P-201" }, stop1.Rows[1].DeliveredPalletIds);
            CollectionAssert.AreEqual(new[] { "P-203" }, stop1.Rows[1].RemainingPalletIds);

            // Stop 2: HALA-B (both remaining pallets sit at the doors).
            var stop2 = result.Stops[2];
            Assert.AreEqual(2, stop2.StopIndex);
            Assert.AreEqual("HALA-B", stop2.HallId);
            Assert.AreEqual(0L, stop2.TemporaryRemovalCount);
            Assert.AreEqual(2L, stop2.DeliveredCount);
            Assert.AreEqual(0, stop2.TemporarilyRemovedPalletIds.Count);
            CollectionAssert.AreEqual(new[] { "P-102", "P-203" }, stop2.DeliveredPalletIds);
            Assert.AreEqual(0, stop2.Rows[0].RemainingPalletIds.Count);
            Assert.AreEqual(0, stop2.Rows[1].RemainingPalletIds.Count);

            Assert.AreEqual(2, result.FinalRows.Count);
            Assert.AreEqual("R1", result.FinalRows[0].RowId);
            Assert.AreEqual(0, result.FinalRows[0].RemainingPalletIds.Count);
            Assert.AreEqual("R2", result.FinalRows[1].RowId);
            Assert.AreEqual(0, result.FinalRows[1].RemainingPalletIds.Count);
        }

        [Test]
        public void BoundaryTwoDeliveriesOnOneStopShareTheSameBlockingPallet()
        {
            // One shared blocker ahead of two pallets for the same hall: removed and
            // counted once at the stop even though it blocks both deliveries.
            var rows = new[]
            {
                new Row("R-MAIN", new[]
                {
                    new Pallet("P-BLOCK", "HALA-X"),
                    new Pallet("P-1", "HALA-A"),
                    new Pallet("P-2", "HALA-A")
                })
            };
            var route = new[] { "HALA-A", "HALA-X" };

            var result = HandballRearUnload.Evaluate(Pallets, rows, route);

            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(2, result.Stops.Count);

            var stop0 = result.Stops[0];
            Assert.AreEqual("HALA-A", stop0.HallId);
            Assert.AreEqual(1L, stop0.TemporaryRemovalCount);
            Assert.AreEqual(2L, stop0.DeliveredCount);
            CollectionAssert.AreEqual(new[] { "P-BLOCK" }, stop0.TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "P-1", "P-2" }, stop0.DeliveredPalletIds);
            CollectionAssert.AreEqual(new[] { "P-BLOCK" }, stop0.Rows[0].TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "P-1", "P-2" }, stop0.Rows[0].DeliveredPalletIds);
            CollectionAssert.AreEqual(new[] { "P-BLOCK" }, stop0.Rows[0].RemainingPalletIds);

            var stop1 = result.Stops[1];
            Assert.AreEqual("HALA-X", stop1.HallId);
            Assert.AreEqual(0L, stop1.TemporaryRemovalCount);
            CollectionAssert.AreEqual(new[] { "P-BLOCK" }, stop1.DeliveredPalletIds);
            Assert.AreEqual(0, stop1.Rows[0].RemainingPalletIds.Count);

            Assert.AreEqual(1L, result.TotalTemporaryRemovals);
            Assert.AreEqual(1L, result.PeakTemporaryRemovals);
            Assert.AreEqual(3L, result.TotalDeliveredPallets);
        }

        [Test]
        public void CargoFitThreeVerdictsGateEvaluationBeforeAnyPlan()
        {
            var unknownNull = HandballRearUnload.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasPlan);
            Assert.AreEqual(0, unknownNull.Stops.Count);
            Assert.AreEqual(0, unknownNull.FinalRows.Count);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);

            var unknownFlag = HandballRearUnload.Evaluate((CargoFit.Feature)128, TypicalRows(), TypicalRoute());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Verdict);
            Assert.AreEqual(Status.Unknown, unknownFlag.State);
            Assert.IsFalse(unknownFlag.HasPlan);
            Assert.AreEqual(0, unknownFlag.Stops.Count);

            var incompatible = HandballRearUnload.Evaluate(
                CargoFit.Feature.Refrigeration, TypicalRows(), TypicalRoute());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatible.State);
            Assert.IsFalse(incompatible.HasPlan);
            Assert.AreEqual(0, incompatible.Stops.Count);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatible.MissingFeatures);

            var incompatibleNone = HandballRearUnload.Evaluate(
                CargoFit.Feature.None, TypicalRows(), TypicalRoute());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatibleNone.State);
            Assert.IsFalse(incompatibleNone.HasPlan);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatibleNone.MissingFeatures);

            var compatibleExtra = HandballRearUnload.Evaluate(
                CargoFit.Feature.Pallets | CargoFit.Feature.LooseBulk, TypicalRows(), TypicalRoute());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Complete, compatibleExtra.State);
            Assert.IsTrue(compatibleExtra.HasPlan);
        }

        [Test]
        public void InvalidIdentifiersDuplicatesAndRangesReturnInvalidData()
        {
            Assert.AreEqual("rows_null",
                HandballRearUnload.Evaluate(Pallets, null, TypicalRoute()).ErrorCode);
            Assert.AreEqual("hall_order_null",
                HandballRearUnload.Evaluate(Pallets, TypicalRows(), null).ErrorCode);
            Assert.AreEqual("rows_count_negative",
                HandballRearUnload.Evaluate(Pallets, new NegativeCountList<Row>(), TypicalRoute()).ErrorCode);
            Assert.AreEqual("hall_order_count_negative",
                HandballRearUnload.Evaluate(Pallets, TypicalRows(), new NegativeCountList<string>()).ErrorCode);
            Assert.AreEqual("invalid_hall_id",
                HandballRearUnload.Evaluate(Pallets, Array.Empty<Row>(), new[] { " HALA-A" }).ErrorCode);
            Assert.AreEqual("duplicate_hall_id",
                HandballRearUnload.Evaluate(Pallets, Array.Empty<Row>(), new[] { "HALA-A", "HALA-A" }).ErrorCode);
            Assert.AreEqual("invalid_row_id",
                HandballRearUnload.Evaluate(Pallets, new[] { new Row(" ", Array.Empty<Pallet>()) }, TypicalRoute()).ErrorCode);
            Assert.AreEqual("duplicate_row_id",
                HandballRearUnload.Evaluate(Pallets, new[]
                {
                    new Row("R1", Array.Empty<Pallet>()),
                    new Row("R1", Array.Empty<Pallet>())
                }, TypicalRoute()).ErrorCode);
            Assert.AreEqual("row_pallets_null",
                HandballRearUnload.Evaluate(Pallets, new[] { new Row("R1", null) }, TypicalRoute()).ErrorCode);
            Assert.AreEqual("row_pallets_count_negative",
                HandballRearUnload.Evaluate(Pallets, new[] { new Row("R1", new NegativeCountList<Pallet>()) }, TypicalRoute()).ErrorCode);
            Assert.AreEqual("invalid_pallet_id",
                HandballRearUnload.Evaluate(Pallets, new[] { new Row("R1", new[] { new Pallet("P1 ", "HALA-A") }) }, new[] { "HALA-A" }).ErrorCode);
            Assert.AreEqual("invalid_pallet_hall_id",
                HandballRearUnload.Evaluate(Pallets, new[] { new Row("R1", new[] { new Pallet("P1", "") }) }, new[] { "HALA-A" }).ErrorCode);

            Assert.AreEqual(Status.InvalidData,
                HandballRearUnload.Evaluate(Pallets, null, TypicalRoute()).State);

            // Duplicate pallet ID across independent rows is rejected.
            var dupCrossRow = HandballRearUnload.Evaluate(Pallets, new[]
            {
                new Row("R1", new[] { new Pallet("P-DUP", "HALA-A") }),
                new Row("R2", new[] { new Pallet("P-DUP", "HALA-A") })
            }, new[] { "HALA-A" });
            Assert.AreEqual(Status.InvalidData, dupCrossRow.State);
            Assert.AreEqual("duplicate_pallet_id", dupCrossRow.ErrorCode);

            // Duplicate pallet ID within one row is rejected.
            var dupSameRow = HandballRearUnload.Evaluate(Pallets, new[]
            {
                new Row("R1", new[]
                {
                    new Pallet("P-DUP", "HALA-A"),
                    new Pallet("P-DUP", "HALA-B")
                })
            }, new[] { "HALA-A", "HALA-B" });
            Assert.AreEqual(Status.InvalidData, dupSameRow.State);
            Assert.AreEqual("duplicate_pallet_id", dupSameRow.ErrorCode);
        }

        [Test]
        public void PalletForHallMissingFromRouteReturnsInfeasible()
        {
            var rows = new[]
            {
                new Row("R1", new[]
                {
                    new Pallet("P-2", "HALA-MISS-B"),
                    new Pallet("P-1", "HALA-OK"),
                    new Pallet("P-3", "HALA-MISS-A"),
                    new Pallet("P-4", "HALA-MISS-B")
                })
            };
            var route = new[] { "HALA-OK" };

            var result = HandballRearUnload.Evaluate(Pallets, rows, route);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.IsFalse(result.HasPlan);
            Assert.AreEqual("hall_not_in_route", result.ErrorCode);
            Assert.AreEqual(0, result.Stops.Count);
            CollectionAssert.AreEqual(new[] { "HALA-MISS-A", "HALA-MISS-B" }, result.UnvisitedHallIds);
            CollectionAssert.AreEqual(new[] { "P-2", "P-3", "P-4" }, result.UndeliveredPalletIds);
        }

        [Test]
        public void EmptyStopAndEmptyManifestRemainComplete()
        {
            var rows = new[]
            {
                new Row("R1", new[] { new Pallet("P-1", "HALA-B") }),
                new Row("R2", Array.Empty<Pallet>())
            };
            var route = new[] { "HALA-A", "HALA-B", "HALA-C" };

            var result = HandballRearUnload.Evaluate(Pallets, rows, route);

            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(0L, result.TotalTemporaryRemovals);
            Assert.AreEqual(1L, result.TotalDeliveredPallets);
            Assert.AreEqual(0L, result.Stops[0].DeliveredCount);
            CollectionAssert.AreEqual(new[] { "P-1" }, result.Stops[0].Rows[0].RemainingPalletIds);
            Assert.AreEqual(1L, result.Stops[1].DeliveredCount);
            Assert.AreEqual(0, result.Stops[1].Rows[0].RemainingPalletIds.Count);
            Assert.AreEqual(0L, result.Stops[2].DeliveredCount);

            var empty = HandballRearUnload.Evaluate(Pallets, Array.Empty<Row>(), Array.Empty<string>());
            Assert.AreEqual(Status.Complete, empty.State);
            Assert.AreEqual(0, empty.Stops.Count);
            Assert.AreEqual(0, empty.FinalRows.Count);
        }

        [Test]
        public void RepeatabilityAndRowPermutationProduceIdenticalPlanWithoutMutatingInput()
        {
            var r1Pallets = new[]
            {
                new Pallet("P-101", "HALA-A"),
                new Pallet("P-102", "HALA-B"),
                new Pallet("P-103", "HALA-C")
            };
            var r2Pallets = new[]
            {
                new Pallet("P-201", "HALA-C"),
                new Pallet("P-202", "HALA-A"),
                new Pallet("P-203", "HALA-B"),
                new Pallet("P-204", "HALA-A")
            };
            var rowsA = new[] { new Row("R2", r2Pallets), new Row("R1", r1Pallets) };
            var rowsB = new[] { new Row("R1", r1Pallets), new Row("R2", r2Pallets) };
            var route = new[] { "HALA-A", "HALA-C", "HALA-B" };

            var first = HandballRearUnload.Evaluate(Pallets, rowsA, route);
            var second = HandballRearUnload.Evaluate(Pallets, rowsB, route);
            var third = HandballRearUnload.Evaluate(Pallets, rowsA, route);

            // Input untouched.
            Assert.AreEqual("R2", rowsA[0].Id);
            Assert.AreEqual("R1", rowsA[1].Id);
            Assert.AreEqual("P-201", r2Pallets[0].Id);
            Assert.AreEqual("P-204", r2Pallets[3].Id);
            Assert.AreEqual("HALA-A", route[0]);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.State, third.State);
            Assert.AreEqual(first.TotalTemporaryRemovals, second.TotalTemporaryRemovals);
            Assert.AreEqual(first.PeakTemporaryRemovals, second.PeakTemporaryRemovals);
            Assert.AreEqual(first.TotalDeliveredPallets, second.TotalDeliveredPallets);
            Assert.AreEqual(first.Stops.Count, second.Stops.Count);
            Assert.AreEqual(first.Stops.Count, third.Stops.Count);
            for (int s = 0; s < first.Stops.Count; s++)
            {
                Assert.AreEqual(first.Stops[s].HallId, second.Stops[s].HallId);
                CollectionAssert.AreEqual(
                    first.Stops[s].TemporarilyRemovedPalletIds,
                    second.Stops[s].TemporarilyRemovedPalletIds);
                CollectionAssert.AreEqual(
                    first.Stops[s].DeliveredPalletIds,
                    second.Stops[s].DeliveredPalletIds);
                for (int r = 0; r < first.Stops[s].Rows.Count; r++)
                {
                    Assert.AreEqual(first.Stops[s].Rows[r].RowId, second.Stops[s].Rows[r].RowId);
                    CollectionAssert.AreEqual(
                        first.Stops[s].Rows[r].TemporarilyRemovedPalletIds,
                        second.Stops[s].Rows[r].TemporarilyRemovedPalletIds);
                    CollectionAssert.AreEqual(
                        first.Stops[s].Rows[r].DeliveredPalletIds,
                        second.Stops[s].Rows[r].DeliveredPalletIds);
                    CollectionAssert.AreEqual(
                        first.Stops[s].Rows[r].RemainingPalletIds,
                        second.Stops[s].Rows[r].RemainingPalletIds);
                    CollectionAssert.AreEqual(
                        first.Stops[s].Rows[r].RemainingPalletIds,
                        third.Stops[s].Rows[r].RemainingPalletIds);
                }
            }
        }

        [Test]
        public void OrdinalRowAndPalletOrderingIsCaseSensitive()
        {
            var rows = new[]
            {
                new Row("a", new[]
                {
                    new Pallet("p-1", "HALA-B"),
                    new Pallet("p-2", "HALA-A")
                }),
                new Row("B", new[]
                {
                    new Pallet("P-1", "HALA-B"),
                    new Pallet("P-2", "HALA-A")
                })
            };
            var route = new[] { "HALA-A", "HALA-B" };

            var result = HandballRearUnload.Evaluate(Pallets, rows, route);

            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual("B", result.Stops[0].Rows[0].RowId);
            Assert.AreEqual("a", result.Stops[0].Rows[1].RowId);
            // Ordinal sorts uppercase ASCII before lowercase: "P-1" < "p-1", "P-2" < "p-2".
            CollectionAssert.AreEqual(new[] { "P-1", "p-1" }, result.Stops[0].TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "P-2", "p-2" }, result.Stops[0].DeliveredPalletIds);
            Assert.AreEqual("B", result.FinalRows[0].RowId);
            Assert.AreEqual("a", result.FinalRows[1].RowId);
        }
    }
}
