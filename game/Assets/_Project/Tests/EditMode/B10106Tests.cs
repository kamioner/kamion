using Game.Gameplay;
using NUnit.Framework;
using Lot = Game.Gameplay.HandballBibLots.Lot;
using Request = Game.Gameplay.HandballBibLots.Request;
using Status = Game.Gameplay.HandballBibLots.Status;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie handball tournament data (WORKING_VALUE).
    public sealed class B10106Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Lot[] TypicalLots() => new[]
        {
            new Lot("L-blue-big", "blue", 10L),
            new Lot("L-blue-a", "blue", 4L),
            new Lot("L-blue-B", "blue", 4L),
            new Lot("L-green-2", "green", 6L),
            new Lot("L-green-1", "green", 3L)
        };

        private static Request[] TypicalRequests() => new[]
        {
            new Request("R-01", "T-Bialystok", "blue", 3L),
            new Request("R-02", "T-Suwalki", "blue", 4L),
            new Request("R-03", "T-Lomza", "green", 5L),
            new Request("R-04", "T-Bielsk", "blue", 11L),
            new Request("R-05", "T-Augustow", "green", 3L)
        };

        [Test]
        public void TypicalScenarioAssignsSmallestSufficientLotAndTracksUndelivered()
        {
            var result = HandballBibLots.Evaluate(Pallets, TypicalLots(), TypicalRequests());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Shortage, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(27L, result.TotalInitialBibs);
            Assert.AreEqual(26L, result.TotalRequestedBibs);
            Assert.AreEqual(15L, result.TotalAssignedBibs);
            Assert.AreEqual(11L, result.TotalUndeliveredBibs);
            Assert.AreEqual(12L, result.TotalRemainingBibs);

            Assert.AreEqual(4, result.Assignments.Count);
            CollectionAssert.AreEqual(
                new[] { "L-blue-B", "L-blue-a", "L-green-2", "L-green-1" },
                result.AssignedLotIds);

            Assert.AreEqual("R-01", result.Assignments[0].RequestId);
            Assert.AreEqual("T-Bialystok", result.Assignments[0].TeamId);
            Assert.AreEqual("blue", result.Assignments[0].ColorId);
            Assert.AreEqual(3L, result.Assignments[0].RequestedCount);
            Assert.AreEqual("L-blue-B", result.Assignments[0].LotId);
            Assert.AreEqual(1L, result.Assignments[0].LotRemainingAfter);

            Assert.AreEqual("R-02", result.Assignments[1].RequestId);
            Assert.AreEqual("L-blue-a", result.Assignments[1].LotId);
            Assert.AreEqual(0L, result.Assignments[1].LotRemainingAfter);

            Assert.AreEqual("R-03", result.Assignments[2].RequestId);
            Assert.AreEqual("L-green-2", result.Assignments[2].LotId);
            Assert.AreEqual(1L, result.Assignments[2].LotRemainingAfter);

            Assert.AreEqual("R-05", result.Assignments[3].RequestId);
            Assert.AreEqual("L-green-1", result.Assignments[3].LotId);
            Assert.AreEqual(0L, result.Assignments[3].LotRemainingAfter);

            Assert.AreEqual(1, result.Undelivered.Count);
            Assert.AreEqual("R-04", result.Undelivered[0].RequestId);
            Assert.AreEqual("T-Bielsk", result.Undelivered[0].TeamId);
            Assert.AreEqual("blue", result.Undelivered[0].ColorId);
            Assert.AreEqual(11L, result.Undelivered[0].RequestedCount);
            Assert.AreEqual(10L, result.Undelivered[0].LargestAvailableLotInColor);

            Assert.AreEqual(5, result.Lots.Count);
            Assert.AreEqual("L-blue-B", result.Lots[0].LotId);
            Assert.AreEqual(4L, result.Lots[0].InitialQuantity);
            Assert.AreEqual(3L, result.Lots[0].AssignedQuantity);
            Assert.AreEqual(1L, result.Lots[0].RemainingQuantity);

            Assert.AreEqual("L-blue-a", result.Lots[1].LotId);
            Assert.AreEqual(4L, result.Lots[1].AssignedQuantity);
            Assert.AreEqual(0L, result.Lots[1].RemainingQuantity);

            Assert.AreEqual("L-blue-big", result.Lots[2].LotId);
            Assert.AreEqual(0L, result.Lots[2].AssignedQuantity);
            Assert.AreEqual(10L, result.Lots[2].RemainingQuantity);

            Assert.AreEqual("L-green-1", result.Lots[3].LotId);
            Assert.AreEqual(3L, result.Lots[3].AssignedQuantity);
            Assert.AreEqual(0L, result.Lots[3].RemainingQuantity);

            Assert.AreEqual("L-green-2", result.Lots[4].LotId);
            Assert.AreEqual(5L, result.Lots[4].AssignedQuantity);
            Assert.AreEqual(1L, result.Lots[4].RemainingQuantity);
        }

        [Test]
        public void FailedReservationLeavesFullStateForNextTeam()
        {
            // Combined blue stock is 10, but no single lot can cover 6.
            var splitLots = new[]
            {
                new Lot("L-b", "blue", 5L),
                new Lot("L-a", "blue", 5L)
            };
            var requests = new[]
            {
                new Request("R-fail", "T-1", "blue", 6L),
                new Request("R-ok1", "T-2", "blue", 5L),
                new Request("R-ok2", "T-3", "blue", 5L)
            };

            var result = HandballBibLots.Evaluate(Pallets, splitLots, requests);

            Assert.AreEqual(Status.Shortage, result.State);
            Assert.AreEqual(10L, result.TotalInitialBibs);
            Assert.AreEqual(16L, result.TotalRequestedBibs);
            Assert.AreEqual(10L, result.TotalAssignedBibs);
            Assert.AreEqual(6L, result.TotalUndeliveredBibs);
            Assert.AreEqual(0L, result.TotalRemainingBibs);

            Assert.AreEqual(1, result.Undelivered.Count);
            Assert.AreEqual("R-fail", result.Undelivered[0].RequestId);
            Assert.AreEqual(5L, result.Undelivered[0].LargestAvailableLotInColor);

            Assert.AreEqual(2, result.Assignments.Count);
            Assert.AreEqual("R-ok1", result.Assignments[0].RequestId);
            Assert.AreEqual("L-a", result.Assignments[0].LotId);
            Assert.AreEqual(0L, result.Assignments[0].LotRemainingAfter);
            Assert.AreEqual("R-ok2", result.Assignments[1].RequestId);
            Assert.AreEqual("L-b", result.Assignments[1].LotId);
            Assert.AreEqual(0L, result.Assignments[1].LotRemainingAfter);
            CollectionAssert.AreEqual(new[] { "L-a", "L-b" }, result.AssignedLotIds);

            // Single smaller lot also remains completely untouched after a failed reservation.
            var singleLot = HandballBibLots.Evaluate(
                Pallets,
                new[] { new Lot("L-only", "green", 3L) },
                new[]
                {
                    new Request("R-too-big", "T-1", "green", 4L),
                    new Request("R-fits-full", "T-2", "green", 3L)
                });
            Assert.AreEqual(Status.Shortage, singleLot.State);
            Assert.AreEqual(1, singleLot.Undelivered.Count);
            Assert.AreEqual("R-too-big", singleLot.Undelivered[0].RequestId);
            Assert.AreEqual(3L, singleLot.Undelivered[0].LargestAvailableLotInColor);
            Assert.AreEqual(1, singleLot.Assignments.Count);
            Assert.AreEqual("R-fits-full", singleLot.Assignments[0].RequestId);
            Assert.AreEqual("L-only", singleLot.Assignments[0].LotId);
            Assert.AreEqual(0L, singleLot.Assignments[0].LotRemainingAfter);
        }

        [Test]
        public void BestFitUsesCurrentRemainingAndBreaksTiesOrdinal()
        {
            var lots = new[]
            {
                new Lot("LOT-a", "red", 12L),
                new Lot("LOT-B", "red", 5L),
                new Lot("LOT-c", "red", 6L)
            };
            var requests = new[]
            {
                // Only LOT-a (12) can satisfy 7; remaining becomes 5 (ties LOT-B).
                new Request("R-1", "T-1", "red", 7L),
                // Tie at 5 between LOT-B and shrunk LOT-a; ordinal 'B' < 'a' picks LOT-B.
                new Request("R-2", "T-2", "red", 5L),
                // Picks shrunk LOT-a (5) over untouched LOT-c (6).
                new Request("R-3", "T-3", "red", 5L),
                // Exact fit on LOT-c (6).
                new Request("R-4", "T-4", "red", 6L)
            };

            var result = HandballBibLots.Evaluate(Pallets, lots, requests);

            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(0, result.Undelivered.Count);
            Assert.AreEqual(23L, result.TotalInitialBibs);
            Assert.AreEqual(23L, result.TotalAssignedBibs);
            Assert.AreEqual(0L, result.TotalRemainingBibs);
            CollectionAssert.AreEqual(
                new[] { "LOT-a", "LOT-B", "LOT-a", "LOT-c" },
                result.AssignedLotIds);
            Assert.AreEqual(5L, result.Assignments[0].LotRemainingAfter);
            Assert.AreEqual(0L, result.Assignments[1].LotRemainingAfter);
            Assert.AreEqual(0L, result.Assignments[2].LotRemainingAfter);
            Assert.AreEqual(0L, result.Assignments[3].LotRemainingAfter);
        }

        [Test]
        public void HandlesZeroLotMissingColorAndEmptyRequests()
        {
            var resultMissingColor = HandballBibLots.Evaluate(
                Pallets,
                new[]
                {
                    new Lot("L-empty", "blue", 0L),
                    new Lot("L-small", "blue", 2L)
                },
                new[]
                {
                    new Request("R-yellow", "T-1", "yellow", 1L),
                    new Request("R-exact", "T-2", "blue", 2L)
                });

            Assert.AreEqual(Status.Shortage, resultMissingColor.State);
            Assert.AreEqual(1, resultMissingColor.Undelivered.Count);
            Assert.AreEqual("R-yellow", resultMissingColor.Undelivered[0].RequestId);
            Assert.AreEqual(0L, resultMissingColor.Undelivered[0].LargestAvailableLotInColor);
            CollectionAssert.AreEqual(new[] { "L-small" }, resultMissingColor.AssignedLotIds);
            Assert.AreEqual(0L, resultMissingColor.TotalRemainingBibs);

            var resultEmptyRequests = HandballBibLots.Evaluate(
                Pallets,
                new[] { new Lot("L-1", "blue", 4L) },
                new Request[0]);

            Assert.AreEqual(Status.Complete, resultEmptyRequests.State);
            Assert.IsTrue(resultEmptyRequests.HasResult);
            Assert.AreEqual(4L, resultEmptyRequests.TotalInitialBibs);
            Assert.AreEqual(0L, resultEmptyRequests.TotalRequestedBibs);
            Assert.AreEqual(4L, resultEmptyRequests.TotalRemainingBibs);
            Assert.AreEqual(0, resultEmptyRequests.Assignments.Count);
            Assert.AreEqual(0, resultEmptyRequests.Undelivered.Count);
        }

        [Test]
        public void CargoFitVerdictsReturnWithoutResultBeforeValidation()
        {
            var unknownNull = HandballBibLots.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasResult);
            Assert.AreEqual(0, unknownNull.Assignments.Count);
            Assert.AreEqual(0, unknownNull.AssignedLotIds.Count);
            Assert.AreEqual(0, unknownNull.Undelivered.Count);
            Assert.AreEqual(0, unknownNull.Lots.Count);

            var unknownBits = HandballBibLots.Evaluate(
                (CargoFit.Feature)8, TypicalLots(), TypicalRequests());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasResult);

            var incompatible = HandballBibLots.Evaluate(
                CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatible.State);
            Assert.IsFalse(incompatible.HasResult);
            CollectionAssert.AreEqual(
                new[] { CargoFit.Feature.Pallets },
                incompatible.MissingFeatures);

            var compatibleExtra = HandballBibLots.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                new[] { new Lot("L-1", "blue", 3L) },
                new[] { new Request("R-1", "T-1", "blue", 3L) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Complete, compatibleExtra.State);
            Assert.IsTrue(compatibleExtra.HasResult);
        }

        [Test]
        public void RejectsInvalidIdentifiersDuplicatesAndRanges()
        {
            var lots = TypicalLots();
            var requests = TypicalRequests();

            Assert.AreEqual(Status.InvalidData,
                HandballBibLots.Evaluate(Pallets, null, requests).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBibLots.Evaluate(Pallets, lots, null).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBibLots.Evaluate(Pallets,
                    new[] { new Lot(" ", "blue", 1L) }, requests).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBibLots.Evaluate(Pallets,
                    new[] { new Lot(" L-1", "blue", 1L) }, requests).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBibLots.Evaluate(Pallets,
                    new[] { new Lot("L-1", "blue ", 1L) }, requests).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBibLots.Evaluate(Pallets,
                    new[] { new Lot("L-1", "blue", -1L) }, requests).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBibLots.Evaluate(Pallets,
                    new[]
                    {
                        new Lot("L-dup", "blue", 2L),
                        new Lot("L-dup", "green", 3L)
                    },
                    new Request[0]).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBibLots.Evaluate(Pallets, lots,
                    new[] { new Request("", "T-1", "blue", 1L) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBibLots.Evaluate(Pallets, lots,
                    new[] { new Request("R-1", " T-1", "blue", 1L) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBibLots.Evaluate(Pallets, lots,
                    new[] { new Request("R-1", "T-1", "blue ", 1L) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBibLots.Evaluate(Pallets, lots,
                    new[] { new Request("R-1", "T-1", "blue", 0L) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBibLots.Evaluate(Pallets, lots,
                    new[] { new Request("R-1", "T-1", "blue", -2L) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBibLots.Evaluate(Pallets, lots,
                    new[]
                    {
                        new Request("R-dup", "T-1", "blue", 1L),
                        new Request("R-dup", "T-2", "blue", 1L)
                    }).State);
        }

        [Test]
        public void DetectsArithmeticOverflowAsInvalidData()
        {
            var lotOverflow = HandballBibLots.Evaluate(
                Pallets,
                new[]
                {
                    new Lot("L-1", "blue", long.MaxValue),
                    new Lot("L-2", "blue", 1L)
                },
                new Request[0]);
            Assert.AreEqual(Status.InvalidData, lotOverflow.State);
            Assert.IsFalse(lotOverflow.HasResult);

            var requestOverflow = HandballBibLots.Evaluate(
                Pallets,
                new[] { new Lot("L-1", "blue", 10L) },
                new[]
                {
                    new Request("R-1", "T-1", "blue", long.MaxValue),
                    new Request("R-2", "T-2", "blue", 1L)
                });
            Assert.AreEqual(Status.InvalidData, requestOverflow.State);
            Assert.IsFalse(requestOverflow.HasResult);
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInputs()
        {
            var lots = TypicalLots();
            var requests = TypicalRequests();
            var lotsBefore = (Lot[])lots.Clone();
            var requestsBefore = (Request[])requests.Clone();

            var first = HandballBibLots.Evaluate(Pallets, lots, requests);
            var second = HandballBibLots.Evaluate(Pallets, lots, requests);

            var reversedLots = new Lot[lots.Length];
            for (int i = 0; i < lots.Length; i++)
                reversedLots[i] = lots[lots.Length - 1 - i];
            var third = HandballBibLots.Evaluate(Pallets, reversedLots, requests);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.State, third.State);
            Assert.AreEqual(first.TotalAssignedBibs, second.TotalAssignedBibs);
            Assert.AreEqual(first.TotalRemainingBibs, third.TotalRemainingBibs);
            CollectionAssert.AreEqual(first.AssignedLotIds, second.AssignedLotIds);
            CollectionAssert.AreEqual(first.AssignedLotIds, third.AssignedLotIds);
            Assert.AreEqual(first.Undelivered.Count, third.Undelivered.Count);
            Assert.AreEqual(first.Undelivered[0].RequestId, third.Undelivered[0].RequestId);
            Assert.AreEqual(first.Lots.Count, third.Lots.Count);
            for (int i = 0; i < first.Lots.Count; i++)
            {
                Assert.AreEqual(first.Lots[i].LotId, third.Lots[i].LotId);
                Assert.AreEqual(first.Lots[i].RemainingQuantity, third.Lots[i].RemainingQuantity);
            }

            CollectionAssert.AreEqual(lotsBefore, lots);
            CollectionAssert.AreEqual(requestsBefore, requests);
        }
    }
}
