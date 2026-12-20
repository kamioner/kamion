using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CurlingRearUnload;

namespace Game.Tests.EditMode
{
    public class B10012Tests
    {
        // WORKING_VALUE — fictional Podlasie curling tournament halls and pallet IDs.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void FeasibleLifoRouteUnloadsInRearOrderWithoutMutatingInput()
        {
            var stops = new[] { "H-Bia", "H-Sok", "H-Gra" };
            var pallets = new[]
            {
                new Pallet("P301", "H-Gra"),
                new Pallet("P201", "H-Sok"),
                new Pallet("P102", "H-Bia"),
                new Pallet("P101", "H-Bia")
            };
            var stopsCopy = (string[])stops.Clone();
            var palletsCopy = (Pallet[])pallets.Clone();

            var result = Check(Pallets, stops, pallets);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Feasible, result.Status);
            Assert.IsNotNull(result.Result);
            Assert.IsNull(result.Result.FirstBlock);
            CollectionAssert.AreEqual(
                new[] { "P101", "P102", "P201", "P301" },
                result.Result.UnloadedPalletIds);
            CollectionAssert.AreEqual(stopsCopy, stops);
            CollectionAssert.AreEqual(palletsCopy, pallets);
        }

        [Test]
        public void TwoPalletsForSameStopUnblockDeeperPalletOnlyAfterFirstIsRemoved()
        {
            // Removing P-Bia-Rear exposes P-Bia-Deep, which in turn exposes P-Gra.
            var feasible = Check(
                Pallets,
                new[] { "H-Bia", "H-Gra" },
                new[]
                {
                    new Pallet("P-Gra", "H-Gra"),
                    new Pallet("P-Bia-Deep", "H-Bia"),
                    new Pallet("P-Bia-Rear", "H-Bia")
                });

            Assert.AreEqual(Outcome.Feasible, feasible.Status);
            Assert.IsNull(feasible.Result.FirstBlock);
            CollectionAssert.AreEqual(
                new[] { "P-Bia-Rear", "P-Bia-Deep", "P-Gra" },
                feasible.Result.UnloadedPalletIds);

            // When another hall's pallet sits between them, only the rear pallet unloads before blocking.
            var blocked = Check(
                Pallets,
                new[] { "H-Bia", "H-Gra" },
                new[]
                {
                    new Pallet("P-Bia-Deep", "H-Bia"),
                    new Pallet("P-Gra", "H-Gra"),
                    new Pallet("P-Bia-Rear", "H-Bia")
                });

            Assert.AreEqual(Outcome.Infeasible, blocked.Status);
            CollectionAssert.AreEqual(new[] { "P-Bia-Rear" }, blocked.Result.UnloadedPalletIds);
            Assert.IsTrue(blocked.Result.FirstBlock.HasValue);
            Assert.AreEqual(0, blocked.Result.FirstBlock.Value.StopIndex);
            Assert.AreEqual("H-Bia", blocked.Result.FirstBlock.Value.StopId);
            Assert.AreEqual("P-Bia-Deep", blocked.Result.FirstBlock.Value.BlockedPalletId);
            Assert.AreEqual("P-Gra", blocked.Result.FirstBlock.Value.BlockingPalletId);
            Assert.AreEqual(1, blocked.Result.FirstBlock.Value.BlockedDepthFromRear);
        }

        [Test]
        public void ReportsFirstBlockageWithNearestBlockedPalletAndExactDepth()
        {
            var firstStopBlocked = Check(
                Pallets,
                new[] { "H1", "H2", "H3" },
                new[]
                {
                    new Pallet("P1", "H1"),
                    new Pallet("P2", "H1"),
                    new Pallet("P3", "H2"),
                    new Pallet("P4", "H3")
                });

            Assert.AreEqual(Outcome.Infeasible, firstStopBlocked.Status);
            Assert.AreEqual(0, firstStopBlocked.Result.UnloadedPalletIds.Count);
            Assert.AreEqual(0, firstStopBlocked.Result.FirstBlock.Value.StopIndex);
            Assert.AreEqual("H1", firstStopBlocked.Result.FirstBlock.Value.StopId);
            Assert.AreEqual("P2", firstStopBlocked.Result.FirstBlock.Value.BlockedPalletId);
            Assert.AreEqual("P4", firstStopBlocked.Result.FirstBlock.Value.BlockingPalletId);
            Assert.AreEqual(2, firstStopBlocked.Result.FirstBlock.Value.BlockedDepthFromRear);

            var laterStopBlocked = Check(
                Pallets,
                new[] { "H1", "H2", "H3" },
                new[]
                {
                    new Pallet("P2", "H2"),
                    new Pallet("P3", "H3"),
                    new Pallet("P1", "H1")
                });

            Assert.AreEqual(Outcome.Infeasible, laterStopBlocked.Status);
            CollectionAssert.AreEqual(new[] { "P1" }, laterStopBlocked.Result.UnloadedPalletIds);
            Assert.AreEqual(1, laterStopBlocked.Result.FirstBlock.Value.StopIndex);
            Assert.AreEqual("H2", laterStopBlocked.Result.FirstBlock.Value.StopId);
            Assert.AreEqual("P2", laterStopBlocked.Result.FirstBlock.Value.BlockedPalletId);
            Assert.AreEqual("P3", laterStopBlocked.Result.FirstBlock.Value.BlockingPalletId);
            Assert.AreEqual(1, laterStopBlocked.Result.FirstBlock.Value.BlockedDepthFromRear);
        }

        [Test]
        public void EmptyTrailerAndStopsWithoutPalletsAreFeasible()
        {
            var bothEmpty = Check(Pallets, new string[0], new Pallet[0]);
            Assert.AreEqual(Outcome.Feasible, bothEmpty.Status);
            Assert.AreEqual(0, bothEmpty.Result.UnloadedPalletIds.Count);
            Assert.IsNull(bothEmpty.Result.FirstBlock);

            var stopsOnly = Check(Pallets, new[] { "H1", "H2" }, new Pallet[0]);
            Assert.AreEqual(Outcome.Feasible, stopsOnly.Status);
            Assert.AreEqual(0, stopsOnly.Result.UnloadedPalletIds.Count);

            var middleStopOnly = Check(
                Pallets,
                new[] { "H1", "H2", "H3" },
                new[] { new Pallet("P2", "H2") });
            Assert.AreEqual(Outcome.Feasible, middleStopOnly.Status);
            CollectionAssert.AreEqual(new[] { "P2" }, middleStopOnly.Result.UnloadedPalletIds);
        }

        [Test]
        public void InvalidInputsReturnInvalidDataEvenWhenEarlierPalletsAreBlocked()
        {
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, null, new Pallet[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { "H1" }, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new string[] { null }, new Pallet[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { "   " }, new Pallet[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { "H1", "H1" }, new Pallet[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new string[0], new[] { new Pallet("P1", "H1") }).Status);

            var badPallets = new[]
            {
                default(Pallet),
                new Pallet(" ", "H1"),
                new Pallet("P1", ""),
                new Pallet("P1", "H1"),
                new Pallet("P9", "H-MISSING")
            };

            foreach (var bad in badPallets)
            {
                // P1 (H1) is already blocked by P2 (H2), but validation must still reject bad data.
                var result = Check(
                    Pallets,
                    new[] { "H1", "H2" },
                    new[] { bad, new Pallet("P1", "H1"), new Pallet("P2", "H2") });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Result);
            }
        }

        [Test]
        public void StopAndPalletIdentifiersUseOrdinalComparison()
        {
            var distinctCases = Check(
                Pallets,
                new[] { "H1", "h1" },
                new[] { new Pallet("p1", "h1"), new Pallet("P1", "H1") });

            Assert.AreEqual(Outcome.Feasible, distinctCases.Status);
            CollectionAssert.AreEqual(
                new[] { "P1", "p1" },
                distinctCases.Result.UnloadedPalletIds);

            var wrongCaseStop = Check(
                Pallets,
                new[] { "H1" },
                new[] { new Pallet("P1", "h1") });
            Assert.AreEqual(Outcome.InvalidData, wrongCaseStop.Status);
            Assert.IsNull(wrongCaseStop.Result);
        }

        [Test]
        public void CargoFitVerdictPrecedesInputValidation()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[]
                     { null, (CargoFit.Feature)8, CargoFit.Feature.None, CargoFit.Feature.Refrigeration })
            {
                var result = Check(declared, null, null);
                var expected = declared == CargoFit.Feature.None || declared == CargoFit.Feature.Refrigeration
                    ? CargoFit.Verdict.Incompatible
                    : CargoFit.Verdict.Unknown;
                Assert.AreEqual(expected, result.Fit);
                Assert.AreEqual(Outcome.CargoBlocked, result.Status);
                Assert.IsNull(result.Result);
            }

            var combined = Check(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                new[] { "H1" },
                new[] { new Pallet("P1", "H1") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, combined.Fit);
            Assert.AreEqual(Outcome.Feasible, combined.Status);
        }

        [Test]
        public void RepeatedCallsAreDeterministic()
        {
            var stops = new[] { "H1", "H2" };
            var pallets = new[] { new Pallet("P1", "H1"), new Pallet("P2", "H2") };

            var first = Check(Pallets, stops, pallets);
            var second = Check(Pallets, stops, pallets);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            CollectionAssert.AreEqual(first.Result.UnloadedPalletIds, second.Result.UnloadedPalletIds);
            Assert.AreEqual(first.Result.FirstBlock, second.Result.FirstBlock);
        }
    }
}
