using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Pallet = Game.Gameplay.VolleyballRearAccess.Pallet;
using Row = Game.Gameplay.VolleyballRearAccess.Row;
using Status = Game.Gameplay.VolleyballRearAccess.Status;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie volleyball tournament pallet manifest (WORKING_VALUE).
    public sealed class B9810Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Row[] TypicalRows() => new[]
        {
            new Row("R2", new[]
            {
                new Pallet("P-201", "H-CENTRUM"),
                new Pallet("P-202", "H-POLNOC"),
                new Pallet("P-203", "H-ZACHOD"),
                new Pallet("P-204", "H-POLNOC")
            }),
            new Row("R1", new[]
            {
                new Pallet("P-101", "H-POLNOC"),
                new Pallet("P-102", "H-ZACHOD"),
                new Pallet("P-103", "H-CENTRUM")
            })
        };

        private static string[] TypicalRoute() => new[]
        {
            "H-POLNOC",
            "H-CENTRUM",
            "H-ZACHOD"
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
            var result = VolleyballRearAccess.Evaluate(Pallets, TypicalRows(), TypicalRoute());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.IsNull(result.ErrorCode);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(3, result.Stops.Count);
            Assert.AreEqual(3L, result.TotalTemporaryRemovals);
            Assert.AreEqual(2L, result.PeakTemporaryRemovals);
            Assert.AreEqual(7L, result.TotalDeliveredPallets);

            // Stop 0: H-POLNOC (P-201 blocks both P-202 and P-204; counted once).
            var stop0 = result.Stops[0];
            Assert.AreEqual(0, stop0.StopIndex);
            Assert.AreEqual("H-POLNOC", stop0.HallId);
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

            // Stop 1: H-CENTRUM (P-201 is now at door in R2; P-102 blocks P-103 in R1).
            var stop1 = result.Stops[1];
            Assert.AreEqual(1, stop1.StopIndex);
            Assert.AreEqual("H-CENTRUM", stop1.HallId);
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

            // Stop 2: H-ZACHOD (both remaining pallets sit at the doors).
            var stop2 = result.Stops[2];
            Assert.AreEqual(2, stop2.StopIndex);
            Assert.AreEqual("H-ZACHOD", stop2.HallId);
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
        public void BoundaryPalletAtDoorRequiresNoRemovals()
        {
            var rows = new[]
            {
                new Row("R-MAIN", new[]
                {
                    new Pallet("P-DOOR-1", "H-A"),
                    new Pallet("P-DOOR-2", "H-B"),
                    new Pallet("P-DOOR-3", "H-C")
                })
            };
            var route = new[] { "H-A", "H-B", "H-C" };

            var result = VolleyballRearAccess.Evaluate(Pallets, rows, route);

            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(0L, result.TotalTemporaryRemovals);
            Assert.AreEqual(0L, result.PeakTemporaryRemovals);
            Assert.AreEqual(3L, result.TotalDeliveredPallets);

            Assert.AreEqual(0L, result.Stops[0].TemporaryRemovalCount);
            CollectionAssert.AreEqual(new[] { "P-DOOR-1" }, result.Stops[0].DeliveredPalletIds);
            CollectionAssert.AreEqual(new[] { "P-DOOR-2", "P-DOOR-3" }, result.Stops[0].Rows[0].RemainingPalletIds);

            Assert.AreEqual(0L, result.Stops[1].TemporaryRemovalCount);
            CollectionAssert.AreEqual(new[] { "P-DOOR-2" }, result.Stops[1].DeliveredPalletIds);
            CollectionAssert.AreEqual(new[] { "P-DOOR-3" }, result.Stops[1].Rows[0].RemainingPalletIds);

            Assert.AreEqual(0L, result.Stops[2].TemporaryRemovalCount);
            CollectionAssert.AreEqual(new[] { "P-DOOR-3" }, result.Stops[2].DeliveredPalletIds);
            Assert.AreEqual(0, result.Stops[2].Rows[0].RemainingPalletIds.Count);
        }

        [Test]
        public void CargoFitUnknownAndIncompatibleReturnVerdictWithoutPlan()
        {
            var unknownNull = VolleyballRearAccess.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasPlan);
            Assert.AreEqual(0, unknownNull.Stops.Count);
            Assert.AreEqual(0, unknownNull.FinalRows.Count);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);

            var unknownFlag = VolleyballRearAccess.Evaluate((CargoFit.Feature)128, TypicalRows(), TypicalRoute());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Verdict);
            Assert.AreEqual(Status.Unknown, unknownFlag.State);
            Assert.IsFalse(unknownFlag.HasPlan);
            Assert.AreEqual(0, unknownFlag.Stops.Count);

            var incompatible = VolleyballRearAccess.Evaluate(
                CargoFit.Feature.Refrigeration, TypicalRows(), TypicalRoute());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatible.State);
            Assert.IsFalse(incompatible.HasPlan);
            Assert.AreEqual(0, incompatible.Stops.Count);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatible.MissingFeatures);

            var incompatibleNone = VolleyballRearAccess.Evaluate(
                CargoFit.Feature.None, TypicalRows(), TypicalRoute());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatibleNone.State);
            Assert.IsFalse(incompatibleNone.HasPlan);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatibleNone.MissingFeatures);

            var compatibleExtra = VolleyballRearAccess.Evaluate(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, TypicalRows(), TypicalRoute());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Complete, compatibleExtra.State);
            Assert.IsTrue(compatibleExtra.HasPlan);
        }

        [Test]
        public void EmptyStopAndEmptyManifestRemainComplete()
        {
            var rows = new[]
            {
                new Row("R1", new[] { new Pallet("P-1", "H-B") }),
                new Row("R2", Array.Empty<Pallet>())
            };
            var route = new[] { "H-A", "H-B", "H-C" };

            var result = VolleyballRearAccess.Evaluate(Pallets, rows, route);

            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(0L, result.TotalTemporaryRemovals);
            Assert.AreEqual(1L, result.TotalDeliveredPallets);
            Assert.AreEqual(0L, result.Stops[0].DeliveredCount);
            CollectionAssert.AreEqual(new[] { "P-1" }, result.Stops[0].Rows[0].RemainingPalletIds);
            Assert.AreEqual(1L, result.Stops[1].DeliveredCount);
            Assert.AreEqual(0, result.Stops[1].Rows[0].RemainingPalletIds.Count);
            Assert.AreEqual(0L, result.Stops[2].DeliveredCount);

            var empty = VolleyballRearAccess.Evaluate(Pallets, Array.Empty<Row>(), Array.Empty<string>());
            Assert.AreEqual(Status.Complete, empty.State);
            Assert.AreEqual(0, empty.Stops.Count);
            Assert.AreEqual(0, empty.FinalRows.Count);
        }

        [Test]
        public void SharedObstacleBehindMultipleDoorOrderPreservesPhysicalOrder()
        {
            // One row with door-side target, shared blocker, second target, third target.
            var rows = new[]
            {
                new Row("R-S", new[]
                {
                    new Pallet("P-X", "H-OTHER"),
                    new Pallet("P-1", "H-TARGET"),
                    new Pallet("P-Y", "H-LATER"),
                    new Pallet("P-2", "H-TARGET"),
                    new Pallet("P-Z", "H-TAIL")
                })
            };
            var route = new[] { "H-TARGET", "H-LATER", "H-OTHER", "H-TAIL" };

            var result = VolleyballRearAccess.Evaluate(Pallets, rows, route);

            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(2L, result.Stops[0].TemporaryRemovalCount);
            CollectionAssert.AreEqual(new[] { "P-X", "P-Y" }, result.Stops[0].TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "P-X", "P-Y" }, result.Stops[0].Rows[0].TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "P-1", "P-2" }, result.Stops[0].Rows[0].DeliveredPalletIds);
            // P-Z stays behind in exact original order.
            CollectionAssert.AreEqual(new[] { "P-X", "P-Y", "P-Z" }, result.Stops[0].Rows[0].RemainingPalletIds);
            Assert.AreEqual(3L, result.TotalTemporaryRemovals); // 2 + 1 + 0 + 0
            Assert.AreEqual(2L, result.PeakTemporaryRemovals);
        }

        [Test]
        public void PalletForHallMissingFromRouteReturnsInfeasible()
        {
            var rows = new[]
            {
                new Row("R1", new[]
                {
                    new Pallet("P-2", "H-MISS-B"),
                    new Pallet("P-1", "H-OK"),
                    new Pallet("P-3", "H-MISS-A"),
                    new Pallet("P-4", "H-MISS-B")
                })
            };
            var route = new[] { "H-OK" };

            var result = VolleyballRearAccess.Evaluate(Pallets, rows, route);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.IsFalse(result.HasPlan);
            Assert.AreEqual("hall_not_in_route", result.ErrorCode);
            Assert.AreEqual(0, result.Stops.Count);
            CollectionAssert.AreEqual(new[] { "H-MISS-A", "H-MISS-B" }, result.UnvisitedHallIds);
            CollectionAssert.AreEqual(new[] { "P-2", "P-3", "P-4" }, result.UndeliveredPalletIds);
        }

        [Test]
        public void InvalidIdentifiersDuplicatesAndRangesReturnInvalidData()
        {
            Assert.AreEqual("rows_null",
                VolleyballRearAccess.Evaluate(Pallets, null, TypicalRoute()).ErrorCode);
            Assert.AreEqual("hall_order_null",
                VolleyballRearAccess.Evaluate(Pallets, TypicalRows(), null).ErrorCode);
            Assert.AreEqual("rows_count_negative",
                VolleyballRearAccess.Evaluate(Pallets, new NegativeCountList<Row>(), TypicalRoute()).ErrorCode);
            Assert.AreEqual("hall_order_count_negative",
                VolleyballRearAccess.Evaluate(Pallets, TypicalRows(), new NegativeCountList<string>()).ErrorCode);
            Assert.AreEqual("invalid_hall_id",
                VolleyballRearAccess.Evaluate(Pallets, Array.Empty<Row>(), new[] { " H-A" }).ErrorCode);
            Assert.AreEqual("duplicate_hall_id",
                VolleyballRearAccess.Evaluate(Pallets, Array.Empty<Row>(), new[] { "H-A", "H-A" }).ErrorCode);
            Assert.AreEqual("invalid_row_id",
                VolleyballRearAccess.Evaluate(Pallets, new[] { new Row(" ", Array.Empty<Pallet>()) }, TypicalRoute()).ErrorCode);
            Assert.AreEqual("duplicate_row_id",
                VolleyballRearAccess.Evaluate(Pallets, new[]
                {
                    new Row("R1", Array.Empty<Pallet>()),
                    new Row("R1", Array.Empty<Pallet>())
                }, TypicalRoute()).ErrorCode);
            Assert.AreEqual("row_pallets_null",
                VolleyballRearAccess.Evaluate(Pallets, new[] { new Row("R1", null) }, TypicalRoute()).ErrorCode);
            Assert.AreEqual("row_pallets_count_negative",
                VolleyballRearAccess.Evaluate(Pallets, new[] { new Row("R1", new NegativeCountList<Pallet>()) }, TypicalRoute()).ErrorCode);
            Assert.AreEqual("invalid_pallet_id",
                VolleyballRearAccess.Evaluate(Pallets, new[] { new Row("R1", new[] { new Pallet("P1 ", "H-A") }) }, new[] { "H-A" }).ErrorCode);
            Assert.AreEqual("invalid_pallet_hall_id",
                VolleyballRearAccess.Evaluate(Pallets, new[] { new Row("R1", new[] { new Pallet("P1", "") }) }, new[] { "H-A" }).ErrorCode);

            // Duplicate pallet ID across independent rows is rejected.
            var dupCrossRow = VolleyballRearAccess.Evaluate(Pallets, new[]
            {
                new Row("R1", new[] { new Pallet("P-DUP", "H-A") }),
                new Row("R2", new[] { new Pallet("P-DUP", "H-A") })
            }, new[] { "H-A" });
            Assert.AreEqual(Status.InvalidData, dupCrossRow.State);
            Assert.AreEqual("duplicate_pallet_id", dupCrossRow.ErrorCode);

            // Duplicate pallet ID within one row is rejected.
            var dupSameRow = VolleyballRearAccess.Evaluate(Pallets, new[]
            {
                new Row("R1", new[]
                {
                    new Pallet("P-DUP", "H-A"),
                    new Pallet("P-DUP", "H-B")
                })
            }, new[] { "H-A", "H-B" });
            Assert.AreEqual(Status.InvalidData, dupSameRow.State);
            Assert.AreEqual("duplicate_pallet_id", dupSameRow.ErrorCode);
        }

        [Test]
        public void RepeatabilityAndRowPermutationProduceIdenticalPlanWithoutMutatingInput()
        {
            var r1Pallets = new[]
            {
                new Pallet("P-101", "H-POLNOC"),
                new Pallet("P-102", "H-ZACHOD"),
                new Pallet("P-103", "H-CENTRUM")
            };
            var r2Pallets = new[]
            {
                new Pallet("P-201", "H-CENTRUM"),
                new Pallet("P-202", "H-POLNOC"),
                new Pallet("P-203", "H-ZACHOD"),
                new Pallet("P-204", "H-POLNOC")
            };
            var rowsA = new[] { new Row("R2", r2Pallets), new Row("R1", r1Pallets) };
            var rowsB = new[] { new Row("R1", r1Pallets), new Row("R2", r2Pallets) };
            var route = new[] { "H-POLNOC", "H-CENTRUM", "H-ZACHOD" };

            var first = VolleyballRearAccess.Evaluate(Pallets, rowsA, route);
            var second = VolleyballRearAccess.Evaluate(Pallets, rowsB, route);

            // Input untouched.
            Assert.AreEqual("R2", rowsA[0].Id);
            Assert.AreEqual("R1", rowsA[1].Id);
            Assert.AreEqual("P-201", r2Pallets[0].Id);
            Assert.AreEqual("P-204", r2Pallets[3].Id);
            Assert.AreEqual("H-POLNOC", route[0]);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalTemporaryRemovals, second.TotalTemporaryRemovals);
            Assert.AreEqual(first.PeakTemporaryRemovals, second.PeakTemporaryRemovals);
            Assert.AreEqual(first.TotalDeliveredPallets, second.TotalDeliveredPallets);
            Assert.AreEqual(first.Stops.Count, second.Stops.Count);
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
                        first.Stops[s].Rows[r].RemainingPalletIds,
                        second.Stops[s].Rows[r].RemainingPalletIds);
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
                    new Pallet("p-1", "H-B"),
                    new Pallet("p-2", "H-A")
                }),
                new Row("B", new[]
                {
                    new Pallet("P-1", "H-B"),
                    new Pallet("P-2", "H-A")
                })
            };
            var route = new[] { "H-A", "H-B" };

            var result = VolleyballRearAccess.Evaluate(Pallets, rows, route);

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
