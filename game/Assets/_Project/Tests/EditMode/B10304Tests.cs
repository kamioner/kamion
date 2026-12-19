using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using FlagLot = Game.Gameplay.MarketFlagLotOrder.FlagLot;
using Outcome = Game.Gameplay.MarketFlagLotOrder.Outcome;
using Request = Game.Gameplay.MarketFlagLotOrder.Request;
using Stall = Game.Gameplay.MarketFlagLotOrder.Stall;
using UnfulfilledReason = Game.Gameplay.MarketFlagLotOrder.UnfulfilledReason;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie Christmas market flag lot counts and continuous simulation minutes (WORKING_VALUE).
    public sealed class B10304Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Stall[] TypicalStalls() => new[]
        {
            new Stall("STO-01"),
            new Stall("STO-02"),
            new Stall("STO-03"),
            new Stall("STO-04")
        };

        private static FlagLot[] TypicalLots() => new[]
        {
            new FlagLot("P-20", "60x90", "czerwony", 15L),
            new FlagLot("P-10", "60x90", "czerwony", 10L),
            new FlagLot("P-30", "60x90", "zielony", 12L),
            new FlagLot("P-40", "40x60", "bialy", 8L)
        };

        [Test]
        public void TypicalScenarioPicksSmallestSufficientLotAndTracksOrder()
        {
            var requests = new[]
            {
                // Out of timestamp order on purpose to verify event-order sorting.
                new Request("Z-3", "STO-03", "60x90", "czerwony", 9L, 12.75),
                new Request("Z-1", "STO-01", "60x90", "czerwony", 8L, 2.50),
                new Request("Z-4", "STO-04", "40x60", "bialy", 8L, 18.00),
                new Request("Z-2", "STO-02", "60x90", "zielony", 5L, 7.25)
            };

            var result = MarketFlagLotOrder.Allocate(Pallets, TypicalLots(), TypicalStalls(), requests);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Output);

            var output = result.Output;
            Assert.AreEqual(4, output.Assignments.Count);
            Assert.AreEqual(0, output.Unfulfilled.Count);

            // Z-1 (t=2.50): smallest sufficient red 60x90 lot is P-10 (10), not P-20 (15). Leaves P-10=2.
            var a0 = output.Assignments[0];
            Assert.AreEqual(0, a0.SequenceIndex);
            Assert.AreEqual("Z-1", a0.RequestId);
            Assert.AreEqual("STO-01", a0.StallId);
            Assert.AreEqual("P-10", a0.LotId);
            Assert.AreEqual(8L, a0.Quantity);
            Assert.AreEqual(10L, a0.LotRemainingBefore);
            Assert.AreEqual(2L, a0.LotRemainingAfter);
            Assert.AreEqual(2.50, a0.RequestedAtMinute);

            // Z-2 (t=7.25): only green 60x90 lot is P-30 (12). Leaves P-30=7.
            var a1 = output.Assignments[1];
            Assert.AreEqual(1, a1.SequenceIndex);
            Assert.AreEqual("Z-2", a1.RequestId);
            Assert.AreEqual("P-30", a1.LotId);
            Assert.AreEqual(12L, a1.LotRemainingBefore);
            Assert.AreEqual(7L, a1.LotRemainingAfter);

            // Z-3 (t=12.75): P-10 has only 2, so picks P-20 (15). Leaves P-20=6.
            var a2 = output.Assignments[2];
            Assert.AreEqual(2, a2.SequenceIndex);
            Assert.AreEqual("Z-3", a2.RequestId);
            Assert.AreEqual("P-20", a2.LotId);
            Assert.AreEqual(15L, a2.LotRemainingBefore);
            Assert.AreEqual(6L, a2.LotRemainingAfter);

            // Z-4 (t=18.00): exact fit on P-40 (8). Leaves P-40=0.
            var a3 = output.Assignments[3];
            Assert.AreEqual(3, a3.SequenceIndex);
            Assert.AreEqual("Z-4", a3.RequestId);
            Assert.AreEqual("P-40", a3.LotId);
            Assert.AreEqual(8L, a3.LotRemainingBefore);
            Assert.AreEqual(0L, a3.LotRemainingAfter);

            // Remaining lots sorted by ordinal lot ID.
            Assert.AreEqual(4, output.RemainingLots.Count);
            Assert.AreEqual("P-10", output.RemainingLots[0].LotId);
            Assert.AreEqual(2L, output.RemainingLots[0].RemainingQuantity);
            Assert.AreEqual("P-20", output.RemainingLots[1].LotId);
            Assert.AreEqual(6L, output.RemainingLots[1].RemainingQuantity);
            Assert.AreEqual("P-30", output.RemainingLots[2].LotId);
            Assert.AreEqual(7L, output.RemainingLots[2].RemainingQuantity);
            Assert.AreEqual("P-40", output.RemainingLots[3].LotId);
            Assert.AreEqual(0L, output.RemainingLots[3].RemainingQuantity);

            Assert.AreEqual(45L, output.TotalInitialStock);
            Assert.AreEqual(15L, output.TotalRemainingStock);
            Assert.AreEqual(30L, output.TotalRequested);
            Assert.AreEqual(30L, output.TotalAssigned);
            Assert.AreEqual(0L, output.TotalUnfulfilled);
        }

        [Test]
        public void FailedAllocationLeavesFullLotStateForNextStall()
        {
            var lots = new[]
            {
                new FlagLot("P-A", "60x90", "granatowy", 10L),
                new FlagLot("P-B", "60x90", "granatowy", 6L)
            };
            var stalls = new[]
            {
                new Stall("STO-1"),
                new Stall("STO-2"),
                new Stall("STO-3")
            };
            var requests = new[]
            {
                // Total stock is 16, but no SINGLE lot has 12 -> must fail WITHOUT consuming P-A or P-B.
                new Request("R-1", "STO-1", "60x90", "granatowy", 12L, 5.0),
                // Next stall asks for 8 -> must still see untouched P-A=10 and succeed from P-A.
                new Request("R-2", "STO-2", "60x90", "granatowy", 8L, 6.0),
                // Non-existent format/color combination -> unfulfilled with NoMatchingLot.
                new Request("R-3", "STO-3", "90x150", "zloty", 3L, 7.0)
            };

            var result = MarketFlagLotOrder.Allocate(Pallets, lots, stalls, requests);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Output);

            var output = result.Output;
            Assert.AreEqual(1, output.Assignments.Count);
            Assert.AreEqual(2, output.Unfulfilled.Count);

            var u0 = output.Unfulfilled[0];
            Assert.AreEqual(0, u0.SequenceIndex);
            Assert.AreEqual("R-1", u0.RequestId);
            Assert.AreEqual("STO-1", u0.StallId);
            Assert.AreEqual(12L, u0.RequestedQuantity);
            Assert.AreEqual(UnfulfilledReason.InsufficientSingleLot, u0.Reason);
            Assert.AreEqual(2, u0.MatchingLotCount);
            Assert.AreEqual(10L, u0.LargestMatchingRemaining);

            var a0 = output.Assignments[0];
            Assert.AreEqual(1, a0.SequenceIndex);
            Assert.AreEqual("R-2", a0.RequestId);
            Assert.AreEqual("STO-2", a0.StallId);
            Assert.AreEqual("P-A", a0.LotId);
            Assert.AreEqual(8L, a0.Quantity);
            Assert.AreEqual(10L, a0.LotRemainingBefore);
            Assert.AreEqual(2L, a0.LotRemainingAfter);

            var u1 = output.Unfulfilled[1];
            Assert.AreEqual(2, u1.SequenceIndex);
            Assert.AreEqual("R-3", u1.RequestId);
            Assert.AreEqual(UnfulfilledReason.NoMatchingLot, u1.Reason);
            Assert.AreEqual(0, u1.MatchingLotCount);
            Assert.AreEqual(0L, u1.LargestMatchingRemaining);

            Assert.AreEqual(2L, output.RemainingLots[0].RemainingQuantity);
            Assert.AreEqual(6L, output.RemainingLots[1].RemainingQuantity);
            Assert.AreEqual(16L, output.TotalInitialStock);
            Assert.AreEqual(8L, output.TotalRemainingStock);
            Assert.AreEqual(23L, output.TotalRequested);
            Assert.AreEqual(8L, output.TotalAssigned);
            Assert.AreEqual(15L, output.TotalUnfulfilled);
        }

        [Test]
        public void TiesAreBrokenByOrdinalIdForRequestsAndLots()
        {
            var lots = new[]
            {
                new FlagLot("P-b", "60x90", "czerwony", 10L),
                new FlagLot("P-A", "60x90", "czerwony", 10L),
                new FlagLot("P-a", "60x90", "czerwony", 10L)
            };
            var stalls = new[] { new Stall("S1"), new Stall("S2"), new Stall("S3") };
            var requests = new[]
            {
                new Request("r-b", "S3", "60x90", "czerwony", 6L, 10.0),
                new Request("r-A", "S1", "60x90", "czerwony", 6L, 10.0),
                new Request("r-a", "S2", "60x90", "czerwony", 6L, 10.0)
            };

            var result = MarketFlagLotOrder.Allocate(Pallets, lots, stalls, requests);

            Assert.AreEqual(Outcome.Complete, result.Status);
            // Ordinal order: "r-A" < "r-a" < "r-b" and "P-A" < "P-a" < "P-b".
            Assert.AreEqual("r-A", result.Output.Assignments[0].RequestId);
            Assert.AreEqual("P-A", result.Output.Assignments[0].LotId);

            // After P-A drops to 4, P-a and P-b still tie at 10 -> picks P-a.
            Assert.AreEqual("r-a", result.Output.Assignments[1].RequestId);
            Assert.AreEqual("P-a", result.Output.Assignments[1].LotId);

            // Remaining tie broken: P-b (10) is last sufficient lot.
            Assert.AreEqual("r-b", result.Output.Assignments[2].RequestId);
            Assert.AreEqual("P-b", result.Output.Assignments[2].LotId);
        }

        [Test]
        public void CargoFitChecksRunBeforeInputValidation()
        {
            var unknownNull = MarketFlagLotOrder.Allocate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Error);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = MarketFlagLotOrder.Allocate((CargoFit.Feature)8, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var none = MarketFlagLotOrder.Allocate(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, none.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);
            Assert.IsNull(none.Output);

            var bulk = MarketFlagLotOrder.Allocate(CargoFit.Feature.LooseBulk, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, bulk.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, bulk.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, bulk.MissingFeatures);
            Assert.IsNull(bulk.Output);

            var compatibleExtra = MarketFlagLotOrder.Allocate(
                Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<FlagLot>(),
                Array.Empty<Stall>(),
                Array.Empty<Request>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.FitStatus);
            Assert.AreEqual(Outcome.Complete, compatibleExtra.Status);
            Assert.IsNotNull(compatibleExtra.Output);
            Assert.AreEqual(0, compatibleExtra.Output.Assignments.Count);
            Assert.AreEqual(0, compatibleExtra.Output.Unfulfilled.Count);
            Assert.AreEqual(0, compatibleExtra.Output.RemainingLots.Count);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesAndOverflows()
        {
            var okLots = new[] { new FlagLot("P-1", "60x90", "czerwony", 5L) };
            var okStalls = new[] { new Stall("STO-1") };
            var okReq = new Request("R-1", "STO-1", "60x90", "czerwony", 3L, 1.0);
            var emptyReq = Array.Empty<Request>();

            var invalidCases = new List<MarketFlagLotOrder.Result>
            {
                MarketFlagLotOrder.Allocate(Pallets, null, okStalls, emptyReq),
                MarketFlagLotOrder.Allocate(Pallets, okLots, null, emptyReq),
                MarketFlagLotOrder.Allocate(Pallets, okLots, okStalls, null),
                MarketFlagLotOrder.Allocate(Pallets, okLots, new[] { new Stall(null) }, emptyReq),
                MarketFlagLotOrder.Allocate(Pallets, okLots, new[] { new Stall(" ") }, emptyReq),
                MarketFlagLotOrder.Allocate(Pallets, okLots, new[] { new Stall(" STO-1") }, emptyReq),
                MarketFlagLotOrder.Allocate(Pallets, okLots, new[] { new Stall("STO-1"), new Stall("STO-1") }, emptyReq),
                MarketFlagLotOrder.Allocate(Pallets, new[] { new FlagLot(null, "60x90", "czerwony", 1L) }, okStalls, emptyReq),
                MarketFlagLotOrder.Allocate(Pallets, new[] { new FlagLot("P-1 ", "60x90", "czerwony", 1L) }, okStalls, emptyReq),
                MarketFlagLotOrder.Allocate(Pallets, new[] { okLots[0], okLots[0] }, okStalls, emptyReq),
                MarketFlagLotOrder.Allocate(Pallets, new[] { new FlagLot("P-1", "", "czerwony", 1L) }, okStalls, emptyReq),
                MarketFlagLotOrder.Allocate(Pallets, new[] { new FlagLot("P-1", "60x90", " czerwony", 1L) }, okStalls, emptyReq),
                MarketFlagLotOrder.Allocate(Pallets, new[] { new FlagLot("P-1", "60x90", "czerwony", -1L) }, okStalls, emptyReq),
                MarketFlagLotOrder.Allocate(Pallets, okLots, okStalls, new[] { new Request(null, "STO-1", "60x90", "czerwony", 1L, 0.0) }),
                MarketFlagLotOrder.Allocate(Pallets, okLots, okStalls, new[] { new Request("R-1 ", "STO-1", "60x90", "czerwony", 1L, 0.0) }),
                MarketFlagLotOrder.Allocate(Pallets, okLots, okStalls, new[] { okReq, okReq }),
                MarketFlagLotOrder.Allocate(Pallets, okLots, okStalls, new[] { new Request("R-1", "UNKNOWN", "60x90", "czerwony", 1L, 0.0) }),
                MarketFlagLotOrder.Allocate(Pallets, okLots, okStalls, new[] { new Request("R-1", "STO-1", "60x90 ", "czerwony", 1L, 0.0) }),
                MarketFlagLotOrder.Allocate(Pallets, okLots, okStalls, new[] { new Request("R-1", "STO-1", "60x90", " ", 1L, 0.0) }),
                MarketFlagLotOrder.Allocate(Pallets, okLots, okStalls, new[] { new Request("R-1", "STO-1", "60x90", "czerwony", 0L, 0.0) }),
                MarketFlagLotOrder.Allocate(Pallets, okLots, okStalls, new[] { new Request("R-1", "STO-1", "60x90", "czerwony", -2L, 0.0) }),
                MarketFlagLotOrder.Allocate(Pallets, okLots, okStalls, new[] { new Request("R-1", "STO-1", "60x90", "czerwony", 1L, -0.01) }),
                MarketFlagLotOrder.Allocate(Pallets, okLots, okStalls, new[] { new Request("R-1", "STO-1", "60x90", "czerwony", 1L, double.NaN) }),
                MarketFlagLotOrder.Allocate(Pallets, okLots, okStalls, new[] { new Request("R-1", "STO-1", "60x90", "czerwony", 1L, double.PositiveInfinity) }),
                MarketFlagLotOrder.Allocate(Pallets, okLots, okStalls, new[] { new Request("R-1", "STO-1", "60x90", "czerwony", 1L, double.NegativeInfinity) }),
                // Stock sum overflow
                MarketFlagLotOrder.Allocate(
                    Pallets,
                    new[]
                    {
                        new FlagLot("P-1", "60x90", "czerwony", long.MaxValue),
                        new FlagLot("P-2", "60x90", "czerwony", 1L)
                    },
                    okStalls,
                    emptyReq),
                // Request sum overflow
                MarketFlagLotOrder.Allocate(
                    Pallets,
                    okLots,
                    okStalls,
                    new[]
                    {
                        new Request("R-1", "STO-1", "60x90", "czerwony", long.MaxValue, 1.0),
                        new Request("R-2", "STO-1", "60x90", "czerwony", 1L, 2.0)
                    })
            };

            foreach (var invalid in invalidCases)
            {
                Assert.AreEqual(CargoFit.Verdict.Compatible, invalid.FitStatus, invalid.Error);
                Assert.AreEqual(Outcome.InvalidData, invalid.Status, invalid.Error);
                Assert.IsFalse(string.IsNullOrEmpty(invalid.Error));
                Assert.IsNull(invalid.Output);
            }
        }

        [Test]
        public void ZeroLotIsValidAndNegativeZeroMinuteNormalizesToZero()
        {
            var lots = new[]
            {
                new FlagLot("P-0", "60x90", "czerwony", 0L),
                new FlagLot("P-1", "60x90", "czerwony", 4L)
            };
            var stalls = new[] { new Stall("S1") };
            var requests = new[]
            {
                new Request("R-1", "S1", "60x90", "czerwony", 4L, -0.0)
            };

            var result = MarketFlagLotOrder.Allocate(Pallets, lots, stalls, requests);

            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual("P-1", result.Output.Assignments[0].LotId);
            Assert.AreEqual(0.0, result.Output.Assignments[0].RequestedAtMinute);
            Assert.IsFalse(double.IsNegativeInfinity(1.0 / result.Output.Assignments[0].RequestedAtMinute));
            Assert.AreEqual(0L, result.Output.TotalRemainingStock);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var lots = TypicalLots();
            var stalls = TypicalStalls();
            var requests = new[]
            {
                new Request("R-2", "STO-02", "60x90", "czerwony", 11L, 2.0),
                new Request("R-1", "STO-01", "60x90", "czerwony", 10L, 1.0),
                new Request("R-3", "STO-03", "60x90", "czerwony", 5L, 3.0)
            };

            var lotsSnapshot = (FlagLot[])lots.Clone();
            var stallsSnapshot = (Stall[])stalls.Clone();
            var requestsSnapshot = (Request[])requests.Clone();

            var first = MarketFlagLotOrder.Allocate(Pallets, lots, stalls, requests);
            var second = MarketFlagLotOrder.Allocate(Pallets, lots, stalls, requests);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(Outcome.Infeasible, first.Status);
            Assert.AreEqual(first.Output.Assignments.Count, second.Output.Assignments.Count);
            Assert.AreEqual(first.Output.Unfulfilled.Count, second.Output.Unfulfilled.Count);
            Assert.AreEqual(first.Output.TotalAssigned, second.Output.TotalAssigned);
            Assert.AreEqual(first.Output.TotalUnfulfilled, second.Output.TotalUnfulfilled);
            Assert.AreEqual(first.Output.TotalRemainingStock, second.Output.TotalRemainingStock);

            for (int i = 0; i < first.Output.Assignments.Count; i++)
            {
                Assert.AreEqual(first.Output.Assignments[i].RequestId, second.Output.Assignments[i].RequestId);
                Assert.AreEqual(first.Output.Assignments[i].LotId, second.Output.Assignments[i].LotId);
                Assert.AreEqual(first.Output.Assignments[i].LotRemainingAfter, second.Output.Assignments[i].LotRemainingAfter);
            }

            for (int i = 0; i < first.Output.Unfulfilled.Count; i++)
            {
                Assert.AreEqual(first.Output.Unfulfilled[i].RequestId, second.Output.Unfulfilled[i].RequestId);
                Assert.AreEqual(first.Output.Unfulfilled[i].Reason, second.Output.Unfulfilled[i].Reason);
            }

            // Inputs remain strictly unchanged.
            CollectionAssert.AreEqual(lotsSnapshot, lots);
            CollectionAssert.AreEqual(stallsSnapshot, stalls);
            CollectionAssert.AreEqual(requestsSnapshot, requests);
        }
    }
}
