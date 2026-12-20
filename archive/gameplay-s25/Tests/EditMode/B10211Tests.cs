using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArcheryRearUnload;

namespace Game.Tests.EditMode
{
    // B-10211: fictional archery tournament scenario data, all values WORKING_VALUE.
    // Rows are ordered from the trailer doors (index 0 = closest to the doors).
    public sealed class B10211Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Row[] TypicalRows() => new[]
        {
            new Row("row-A", new[] { "A1", "A2", "A3", "A4" }),
            new Row("row-B", new[] { "B1", "B2", "B3" })
        };

        static Stop[] TypicalStops() => new[]
        {
            new Stop("S1", "tor-1", new[] { new Delivery("D1", "A3") }),
            new Stop("S2", "tor-2", new[] { new Delivery("D2", "B3"), new Delivery("D3", "A4") }),
            new Stop("S3", "tor-3", new[] { new Delivery("D4", "B2") })
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = Evaluate((CargoFit.Feature)8, TypicalRows(), TypicalStops());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatible = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Output);

            var compatible = Evaluate(Pallets, TypicalRows(), TypicalStops());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Unloaded, compatible.Status);
            Assert.IsNotNull(compatible.Output);
        }

        [Test]
        public void SettlesTypicalScenarioWithExactRemovalsAndRemainingRows()
        {
            var (fit, status, output) = Evaluate(Pallets, TypicalRows(), TypicalStops());
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Unloaded, status);
            Assert.IsNotNull(output);
            Assert.IsTrue(output.Complete);
            Assert.AreEqual(-1, output.FailedStopIndex);
            Assert.AreEqual(3, output.Stops.Count);

            // S1: A3 is behind A1 and A2 in row-A; A3 leaves for good.
            var s1 = output.Stops[0];
            Assert.AreEqual("S1", s1.StopId);
            Assert.AreEqual("tor-1", s1.LaneId);
            Assert.AreEqual(1, s1.Deliveries.Count);
            Assert.AreEqual("D1", s1.Deliveries[0].DeliveryId);
            Assert.AreEqual("A3", s1.Deliveries[0].PalletId);
            Assert.AreEqual("row-A", s1.Deliveries[0].RowId);
            Assert.AreEqual(2, s1.Deliveries[0].DepthFromDoor);
            Assert.AreEqual(2, s1.TemporaryRemovals.Count);
            Assert.AreEqual("A1", s1.TemporaryRemovals[0].PalletId);
            Assert.AreEqual("row-A", s1.TemporaryRemovals[0].RowId);
            Assert.AreEqual(0, s1.TemporaryRemovals[0].Depth);
            Assert.AreEqual("A2", s1.TemporaryRemovals[1].PalletId);
            Assert.AreEqual(1, s1.TemporaryRemovals[1].Depth);

            // S2: two deliveries, removals merged per stop and sorted by (RowId ordinal, Depth).
            var s2 = output.Stops[1];
            Assert.AreEqual("S2", s2.StopId);
            Assert.AreEqual(2, s2.Deliveries.Count);
            Assert.AreEqual("D2", s2.Deliveries[0].DeliveryId);
            Assert.AreEqual("B3", s2.Deliveries[0].PalletId);
            Assert.AreEqual("row-B", s2.Deliveries[0].RowId);
            Assert.AreEqual(2, s2.Deliveries[0].DepthFromDoor);
            Assert.AreEqual("D3", s2.Deliveries[1].DeliveryId);
            Assert.AreEqual("A4", s2.Deliveries[1].PalletId);
            Assert.AreEqual("row-A", s2.Deliveries[1].RowId);
            Assert.AreEqual(2, s2.Deliveries[1].DepthFromDoor);
            Assert.AreEqual(4, s2.TemporaryRemovals.Count);
            Assert.AreEqual("A1", s2.TemporaryRemovals[0].PalletId);
            Assert.AreEqual(0, s2.TemporaryRemovals[0].Depth);
            Assert.AreEqual("A2", s2.TemporaryRemovals[1].PalletId);
            Assert.AreEqual(1, s2.TemporaryRemovals[1].Depth);
            Assert.AreEqual("B1", s2.TemporaryRemovals[2].PalletId);
            Assert.AreEqual("row-B", s2.TemporaryRemovals[2].RowId);
            Assert.AreEqual(0, s2.TemporaryRemovals[2].Depth);
            Assert.AreEqual("B2", s2.TemporaryRemovals[3].PalletId);
            Assert.AreEqual(1, s2.TemporaryRemovals[3].Depth);

            // S3: B2 is behind B1 in row-B (B3 already delivered at S2).
            var s3 = output.Stops[2];
            Assert.AreEqual("S3", s3.StopId);
            Assert.AreEqual(1, s3.TemporaryRemovals.Count);
            Assert.AreEqual("B1", s3.TemporaryRemovals[0].PalletId);
            Assert.AreEqual("row-B", s3.TemporaryRemovals[0].RowId);
            Assert.AreEqual(0, s3.TemporaryRemovals[0].Depth);
            Assert.AreEqual("B2", s3.Deliveries[0].PalletId);
            Assert.AreEqual(1, s3.Deliveries[0].DepthFromDoor);

            // Delivered pallets are gone for good, the rest keeps its order.
            Assert.AreEqual(2, output.RemainingRows.Count);
            Assert.AreEqual("row-A", output.RemainingRows[0].RowId);
            CollectionAssert.AreEqual(new[] { "A1", "A2" }, output.RemainingRows[0].Pallets);
            Assert.AreEqual("row-B", output.RemainingRows[1].RowId);
            CollectionAssert.AreEqual(new[] { "B1" }, output.RemainingRows[1].Pallets);
        }

        [Test]
        public void SharedBlockerOfTwoDeliveriesAtOneStopIsCountedOnce()
        {
            var rows = new[] { new Row("row-X", new[] { "X1", "X2", "X3" }) };
            // Boundary: D-a and D-b at the same stop are both blocked by X1.
            var stops = new[]
            {
                new Stop("S-b", "tor-b", new[] { new Delivery("D-a", "X2"), new Delivery("D-b", "X3") })
            };

            var (fit, status, output) = Evaluate(Pallets, rows, stops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Unloaded, status);
            Assert.AreEqual(1, output.Stops.Count);

            var s = output.Stops[0];
            Assert.AreEqual(2, s.Deliveries.Count);
            Assert.AreEqual("D-a", s.Deliveries[0].DeliveryId);
            Assert.AreEqual("X2", s.Deliveries[0].PalletId);
            Assert.AreEqual(1, s.Deliveries[0].DepthFromDoor);
            Assert.AreEqual("D-b", s.Deliveries[1].DeliveryId);
            Assert.AreEqual("X3", s.Deliveries[1].PalletId);
            // X2 was delivered first, so at D-b only X1 still blocks X3.
            Assert.AreEqual(1, s.Deliveries[1].DepthFromDoor);

            // X1 blocks both deliveries but is listed once for the stop.
            Assert.AreEqual(1, s.TemporaryRemovals.Count);
            Assert.AreEqual("X1", s.TemporaryRemovals[0].PalletId);
            Assert.AreEqual("row-X", s.TemporaryRemovals[0].RowId);
            Assert.AreEqual(0, s.TemporaryRemovals[0].Depth);

            CollectionAssert.AreEqual(new[] { "X1" }, output.RemainingRows[0].Pallets);
        }

        [Test]
        public void DeliveryAtTheDoorNeedsNoTemporaryRemovals()
        {
            var rows = new[] { new Row("row-D", new[] { "P1", "P2" }) };
            var stops = new[]
            {
                new Stop("S-d", "tor-d", new[] { new Delivery("D-front", "P1") })
            };

            var (_, status, output) = Evaluate(Pallets, rows, stops);
            Assert.AreEqual(Outcome.Unloaded, status);
            Assert.AreEqual(0, output.Stops[0].TemporaryRemovals.Count);
            Assert.AreEqual(0, output.Stops[0].Deliveries[0].DepthFromDoor);
            CollectionAssert.AreEqual(new[] { "P2" }, output.RemainingRows[0].Pallets);
        }

        [Test]
        public void RejectsInvalidDataBattery()
        {
            var validRows = TypicalRows();
            var validStops = TypicalStops();
            var emptyStops = new Stop[0];
            var oneDelivery = new[] { new Delivery("D1", "A1") };

            // Null collections.
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, null, emptyStops).Status);
            Assert.IsNull(Evaluate(Pallets, null, emptyStops).Output);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validRows, null).Status);

            // Invalid rows and pallets.
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Row("", new[] { "A1" }) }, emptyStops).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Row(" row-A", new[] { "A1" }) }, emptyStops).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { validRows[0], validRows[0] }, emptyStops).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Row("row-A", null) }, emptyStops).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Row("row-A", new[] { " " }) }, emptyStops).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Row("row-A", new[] { "A1", "A1" }) }, emptyStops).Status);
            // Same pallet in two different rows is ambiguous.
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Row("row-A", new[] { "A1" }), new Row("row-B", new[] { "A1" }) },
                    emptyStops).Status);

            // Invalid stops and deliveries.
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, validRows, new[] { new Stop("", "tor-1", oneDelivery) }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, validRows, new[] { validStops[0], validStops[0] }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, validRows, new[] { new Stop("S1", " ", oneDelivery) }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, validRows, new[] { new Stop("S1", "tor-1", null) }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, validRows, new[] { new Stop("S1", "tor-1", new Delivery[0]) }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, validRows, new[] { new Stop("S1", "tor-1", new[] { new Delivery("", "A1") }) }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, validRows, new[] { new Stop("S1", "tor-1", new[] { new Delivery("D1", "A1") }),
                    new Stop("S2", "tor-2", new[] { new Delivery("D1", "A2") }) }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, validRows, new[] { new Stop("S1", "tor-1", new[] { new Delivery("D1", "A1 ") }) }).Status);
            // Unknown pallet reference.
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, validRows, new[] { new Stop("S1", "tor-1", new[] { new Delivery("D1", "ZZZ") }) }).Status);
            Assert.IsNull(Evaluate(Pallets, validRows,
                new[] { new Stop("S1", "tor-1", new[] { new Delivery("D1", "ZZZ") }) }).Output);
        }

        [Test]
        public void AlreadyDeliveredPalletIsInfeasibleNotInvalidData()
        {
            var rows = new[] { new Row("row-A", new[] { "A1", "A2" }) };
            var stops = new[]
            {
                new Stop("S1", "tor-1", new[] { new Delivery("D1", "A1") }),
                // A1 was delivered at S1; delivering it again is feasible data, infeasible plan.
                new Stop("S2", "tor-2", new[] { new Delivery("D2", "A1") })
            };

            var (fit, status, output) = Evaluate(Pallets, rows, stops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Infeasible, status);
            Assert.IsNotNull(output);
            Assert.IsFalse(output.Complete);
            Assert.AreEqual(1, output.Stops.Count);
            Assert.AreEqual("S1", output.Stops[0].StopId);
            Assert.AreEqual(1, output.FailedStopIndex);
            Assert.AreEqual("S2", output.FailedStopId);
            Assert.AreEqual("D2", output.FailedDeliveryId);
            Assert.AreEqual("A1", output.FailedPalletId);
            // Rows snapshot reflects S1 only: A1 is gone, A2 remains.
            CollectionAssert.AreEqual(new[] { "A2" }, output.RemainingRows[0].Pallets);

            // Empty scenario (no rows, no stops) is a valid empty unload.
            var empty = Evaluate(Pallets, new Row[0], new Stop[0]);
            Assert.AreEqual(CargoFit.Verdict.Compatible, empty.Fit);
            Assert.AreEqual(Outcome.Unloaded, empty.Status);
            Assert.IsTrue(empty.Output.Complete);
            Assert.AreEqual(0, empty.Output.Stops.Count);
            Assert.AreEqual(0, empty.Output.RemainingRows.Count);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var rows = TypicalRows();
            var stops = TypicalStops();
            var rowsCopy = new[]
            {
                new[] { "A1", "A2", "A3", "A4" },
                new[] { "B1", "B2", "B3" }
            };
            var stopsCopy = new[]
            {
                new[] { "S1", "tor-1", "D1", "A3" },
                new[] { "S2", "tor-2", "D2", "B3", "D3", "A4" },
                new[] { "S3", "tor-3", "D4", "B2" }
            };

            var first = Evaluate(Pallets, rows, stops);
            var second = Evaluate(Pallets, rows, stops);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.Stops.Count, second.Output.Stops.Count);
            for (int i = 0; i < first.Output.Stops.Count; i++)
            {
                Assert.AreEqual(first.Output.Stops[i].StopId, second.Output.Stops[i].StopId);
                Assert.AreEqual(first.Output.Stops[i].TemporaryRemovals.Count,
                    second.Output.Stops[i].TemporaryRemovals.Count);
                for (int j = 0; j < first.Output.Stops[i].TemporaryRemovals.Count; j++)
                {
                    Assert.AreEqual(first.Output.Stops[i].TemporaryRemovals[j].PalletId,
                        second.Output.Stops[i].TemporaryRemovals[j].PalletId);
                    Assert.AreEqual(first.Output.Stops[i].TemporaryRemovals[j].RowId,
                        second.Output.Stops[i].TemporaryRemovals[j].RowId);
                    Assert.AreEqual(first.Output.Stops[i].TemporaryRemovals[j].Depth,
                        second.Output.Stops[i].TemporaryRemovals[j].Depth);
                }
            }

            // Inputs are not modified: row pallet order and stop deliveries intact.
            for (int i = 0; i < rows.Length; i++)
                CollectionAssert.AreEqual(rowsCopy[i], rows[i].PalletIds);
            Assert.AreEqual(stopsCopy[0][0], stops[0].Id);
            Assert.AreEqual(stopsCopy[0][1], stops[0].LaneId);
            Assert.AreEqual(stopsCopy[0][2], stops[0].Deliveries[0].Id);
            Assert.AreEqual(stopsCopy[0][3], stops[0].Deliveries[0].PalletId);
            Assert.AreEqual(stopsCopy[1][4], stops[1].Deliveries[1].Id);
            Assert.AreEqual(stopsCopy[1][5], stops[1].Deliveries[1].PalletId);
            Assert.AreEqual(stopsCopy[2][3], stops[2].Deliveries[0].PalletId);
        }
    }
}
