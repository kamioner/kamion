using System;
using Game.Gameplay;
using NUnit.Framework;
using BallReturn = Game.Gameplay.VolleyballBallRepair.BallReturn;
using FaultType = Game.Gameplay.VolleyballBallRepair.FaultType;
using Status = Game.Gameplay.VolleyballBallRepair.Status;
using Workshop = Game.Gameplay.VolleyballBallRepair.Workshop;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie volleyball tournament damaged ball returns (WORKING_VALUE).
    // Times are continuous simulation minutes.
    public sealed class B9813Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Workshop[] TypicalWorkshops() => new[]
        {
            new Workshop("WS-B", 2L),
            new Workshop("WS-A", 3L)
        };

        private static FaultType[] TypicalFaultTypes() => new[]
        {
            new FaultType("valve"),
            new FaultType("seam")
        };

        private static BallReturn[] TypicalReturns() => new[]
        {
            new BallReturn("R-5", "WS-A", "seam", 130L),
            new BallReturn("R-2", "WS-A", "seam", 110L),
            new BallReturn("R-1", "WS-A", "seam", 110L),
            new BallReturn("R-4", "WS-A", "seam", 120L),
            new BallReturn("R-3", "WS-A", "seam", 115L),
            new BallReturn("R-7", "WS-A", "valve", 200L),
            new BallReturn("R-6", "WS-A", "valve", 190L),
            new BallReturn("R-9", "WS-B", "seam", 310L),
            new BallReturn("R-8", "WS-B", "seam", 300L),
            new BallReturn("R-10", "WS-B", "valve", 320L)
        };

        [Test]
        public void TypicalTournamentReturnsSplitIntoFullBatchesAndRemainders()
        {
            var result = VolleyballBallRepair.Evaluate(
                Pallets, TypicalWorkshops(), TypicalFaultTypes(), TypicalReturns());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Partial, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(10L, result.TotalReturns);
            Assert.AreEqual(2L, result.TotalFullBatches);
            Assert.AreEqual(3L, result.TotalRemainderBatches);
            Assert.AreEqual(5L, result.TotalFullBatchItems);
            Assert.AreEqual(5L, result.TotalRemainderItems);
            Assert.AreEqual(2, result.FullBatches.Count);
            Assert.AreEqual(3, result.Remainders.Count);
            Assert.AreEqual(4, result.GroupSummaries.Count);

            // Full batch 0: WS-A / seam #1 (limit 3)
            var fb0 = result.FullBatches[0];
            Assert.AreEqual("WS-A", fb0.WorkshopId);
            Assert.AreEqual("seam", fb0.FaultTypeId);
            Assert.AreEqual(1L, fb0.BatchNumber);
            Assert.IsTrue(fb0.IsFull);
            Assert.AreEqual(3L, fb0.BatchLimit);
            Assert.AreEqual(110L, fb0.FirstMinute);
            Assert.AreEqual(115L, fb0.LastMinute);
            CollectionAssert.AreEqual(new[] { "R-1", "R-2", "R-3" }, fb0.ReturnIds);

            // Full batch 1: WS-B / seam #1 (limit 2)
            var fb1 = result.FullBatches[1];
            Assert.AreEqual("WS-B", fb1.WorkshopId);
            Assert.AreEqual("seam", fb1.FaultTypeId);
            Assert.AreEqual(1L, fb1.BatchNumber);
            Assert.IsTrue(fb1.IsFull);
            Assert.AreEqual(2L, fb1.BatchLimit);
            Assert.AreEqual(300L, fb1.FirstMinute);
            Assert.AreEqual(310L, fb1.LastMinute);
            CollectionAssert.AreEqual(new[] { "R-8", "R-9" }, fb1.ReturnIds);

            // Remainder 0: WS-A / seam #2 (2/3)
            var rem0 = result.Remainders[0];
            Assert.AreEqual("WS-A", rem0.WorkshopId);
            Assert.AreEqual("seam", rem0.FaultTypeId);
            Assert.AreEqual(2L, rem0.BatchNumber);
            Assert.IsFalse(rem0.IsFull);
            Assert.AreEqual(3L, rem0.BatchLimit);
            Assert.AreEqual(120L, rem0.FirstMinute);
            Assert.AreEqual(130L, rem0.LastMinute);
            CollectionAssert.AreEqual(new[] { "R-4", "R-5" }, rem0.ReturnIds);

            // Remainder 1: WS-A / valve #1 (2/3)
            var rem1 = result.Remainders[1];
            Assert.AreEqual("WS-A", rem1.WorkshopId);
            Assert.AreEqual("valve", rem1.FaultTypeId);
            Assert.AreEqual(1L, rem1.BatchNumber);
            Assert.IsFalse(rem1.IsFull);
            Assert.AreEqual(3L, rem1.BatchLimit);
            Assert.AreEqual(190L, rem1.FirstMinute);
            Assert.AreEqual(200L, rem1.LastMinute);
            CollectionAssert.AreEqual(new[] { "R-6", "R-7" }, rem1.ReturnIds);

            // Remainder 2: WS-B / valve #1 (1/2)
            var rem2 = result.Remainders[2];
            Assert.AreEqual("WS-B", rem2.WorkshopId);
            Assert.AreEqual("valve", rem2.FaultTypeId);
            Assert.AreEqual(1L, rem2.BatchNumber);
            Assert.IsFalse(rem2.IsFull);
            Assert.AreEqual(2L, rem2.BatchLimit);
            Assert.AreEqual(320L, rem2.FirstMinute);
            Assert.AreEqual(320L, rem2.LastMinute);
            CollectionAssert.AreEqual(new[] { "R-10" }, rem2.ReturnIds);

            // Summaries ordered by (WorkshopId, FaultTypeId) ordinal
            Assert.AreEqual("WS-A", result.GroupSummaries[0].WorkshopId);
            Assert.AreEqual("seam", result.GroupSummaries[0].FaultTypeId);
            Assert.AreEqual(5L, result.GroupSummaries[0].TotalReturns);
            Assert.AreEqual(1L, result.GroupSummaries[0].FullBatchCount);
            Assert.AreEqual(3L, result.GroupSummaries[0].FullBatchItems);
            Assert.AreEqual(2L, result.GroupSummaries[0].RemainderItems);
            Assert.IsTrue(result.GroupSummaries[0].HasRemainder);

            Assert.AreEqual("WS-B", result.GroupSummaries[2].WorkshopId);
            Assert.AreEqual("seam", result.GroupSummaries[2].FaultTypeId);
            Assert.AreEqual(2L, result.GroupSummaries[2].TotalReturns);
            Assert.AreEqual(1L, result.GroupSummaries[2].FullBatchCount);
            Assert.AreEqual(0L, result.GroupSummaries[2].RemainderItems);
            Assert.IsFalse(result.GroupSummaries[2].HasRemainder);

            Assert.AreEqual(
                result.TotalReturns,
                result.TotalFullBatchItems + result.TotalRemainderItems);
        }

        [Test]
        public void BoundaryExactMultipleOfBatchLimitCreatesNoEmptyBatch()
        {
            var workshops = new[] { new Workshop("WS-1", 3L) };
            var faults = new[] { new FaultType("seam") };
            var returns = new[]
            {
                new BallReturn("B-6", "WS-1", "seam", 60L),
                new BallReturn("B-3", "WS-1", "seam", 30L),
                new BallReturn("B-2", "WS-1", "seam", 20L),
                new BallReturn("B-5", "WS-1", "seam", 30L),
                new BallReturn("B-1", "WS-1", "seam", 10L),
                new BallReturn("B-4", "WS-1", "seam", 30L)
            };

            var result = VolleyballBallRepair.Evaluate(Pallets, workshops, faults, returns);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(6L, result.TotalReturns);
            Assert.AreEqual(2L, result.TotalFullBatches);
            Assert.AreEqual(0L, result.TotalRemainderBatches);
            Assert.AreEqual(6L, result.TotalFullBatchItems);
            Assert.AreEqual(0L, result.TotalRemainderItems);
            Assert.AreEqual(2, result.FullBatches.Count);
            Assert.AreEqual(0, result.Remainders.Count);
            Assert.AreEqual(1, result.GroupSummaries.Count);
            Assert.IsFalse(result.GroupSummaries[0].HasRemainder);

            Assert.AreEqual(1L, result.FullBatches[0].BatchNumber);
            Assert.IsTrue(result.FullBatches[0].IsFull);
            Assert.AreEqual(10L, result.FullBatches[0].FirstMinute);
            Assert.AreEqual(30L, result.FullBatches[0].LastMinute);
            CollectionAssert.AreEqual(new[] { "B-1", "B-2", "B-3" }, result.FullBatches[0].ReturnIds);

            Assert.AreEqual(2L, result.FullBatches[1].BatchNumber);
            Assert.IsTrue(result.FullBatches[1].IsFull);
            Assert.AreEqual(30L, result.FullBatches[1].FirstMinute);
            Assert.AreEqual(60L, result.FullBatches[1].LastMinute);
            CollectionAssert.AreEqual(new[] { "B-4", "B-5", "B-6" }, result.FullBatches[1].ReturnIds);
        }

        [Test]
        public void SubLimitReturnsStayInRemaindersOnly()
        {
            var workshops = new[] { new Workshop("WS-A", 4L) };
            var faults = new[] { new FaultType("panel") };
            var returns = new[]
            {
                new BallReturn("P-2", "WS-A", "panel", 50L),
                new BallReturn("P-1", "WS-A", "panel", 40L)
            };

            var result = VolleyballBallRepair.Evaluate(Pallets, workshops, faults, returns);

            Assert.AreEqual(Status.Partial, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(2L, result.TotalReturns);
            Assert.AreEqual(0L, result.TotalFullBatches);
            Assert.AreEqual(1L, result.TotalRemainderBatches);
            Assert.AreEqual(0L, result.TotalFullBatchItems);
            Assert.AreEqual(2L, result.TotalRemainderItems);
            Assert.AreEqual(0, result.FullBatches.Count);
            Assert.AreEqual(1, result.Remainders.Count);
            Assert.IsFalse(result.Remainders[0].IsFull);
            CollectionAssert.AreEqual(new[] { "P-1", "P-2" }, result.Remainders[0].ReturnIds);
        }

        [Test]
        public void EmptyReturnsListProducesEmptyPlanWithoutEmptyBatches()
        {
            var result = VolleyballBallRepair.Evaluate(
                Pallets, TypicalWorkshops(), TypicalFaultTypes(), new BallReturn[0]);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Empty, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(0L, result.TotalReturns);
            Assert.AreEqual(0L, result.TotalFullBatches);
            Assert.AreEqual(0L, result.TotalRemainderBatches);
            Assert.AreEqual(0, result.FullBatches.Count);
            Assert.AreEqual(0, result.Remainders.Count);
            Assert.AreEqual(0, result.GroupSummaries.Count);
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesAndRanges()
        {
            var ws = TypicalWorkshops();
            var ft = TypicalFaultTypes();
            var rt = TypicalReturns();

            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets, null, ft, rt).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets, ws, null, rt).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets, ws, ft, null).State);
            Assert.IsFalse(
                VolleyballBallRepair.Evaluate(Pallets, null, ft, rt).HasPlan);

            // Workshop ID & batch limit errors
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets,
                    new[] { new Workshop(" ", 2L) }, ft, new BallReturn[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets,
                    new[] { new Workshop("WS-A ", 2L) }, ft, new BallReturn[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets,
                    new[] { new Workshop("WS-A", 2L), new Workshop("WS-A", 3L) },
                    ft, new BallReturn[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets,
                    new[] { new Workshop("WS-A", 0L) }, ft, new BallReturn[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets,
                    new[] { new Workshop("WS-A", -1L) }, ft, new BallReturn[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets,
                    new[] { new Workshop("WS-A", long.MinValue) }, ft, new BallReturn[0]).State);

            // Fault type ID errors
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets,
                    ws, new[] { new FaultType("") }, new BallReturn[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets,
                    ws, new[] { new FaultType(" seam") }, new BallReturn[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets,
                    ws, new[] { new FaultType("seam"), new FaultType("seam") },
                    new BallReturn[0]).State);

            // Return ID, reference, and minute errors
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets, ws, ft,
                    new[] { new BallReturn(" ", "WS-A", "seam", 10L) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets, ws, ft,
                    new[] { new BallReturn("R-1 ", "WS-A", "seam", 10L) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets, ws, ft,
                    new[]
                    {
                        new BallReturn("R-1", "WS-A", "seam", 10L),
                        new BallReturn("R-1", "WS-B", "valve", 20L)
                    }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets, ws, ft,
                    new[] { new BallReturn("R-1", "WS-GHOST", "seam", 10L) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets, ws, ft,
                    new[] { new BallReturn("R-1", "WS-A", "ghost", 10L) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets, ws, ft,
                    new[] { new BallReturn("R-1", "WS-A", "seam", -1L) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallRepair.Evaluate(Pallets, ws, ft,
                    new[] { new BallReturn("R-1", "WS-A", "seam", long.MinValue) }).State);
        }

        [Test]
        public void HandlesExtremeLongBatchLimitAndMinuteWithoutOverflow()
        {
            var workshops = new[] { new Workshop("WS-BIG", long.MaxValue) };
            var faults = new[] { new FaultType("seam") };
            var returns = new[]
            {
                new BallReturn("Z-2", "WS-BIG", "seam", long.MaxValue),
                new BallReturn("Z-1", "WS-BIG", "seam", 0L)
            };

            var result = VolleyballBallRepair.Evaluate(Pallets, workshops, faults, returns);

            Assert.AreEqual(Status.Partial, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(0, result.FullBatches.Count);
            Assert.AreEqual(1, result.Remainders.Count);
            Assert.AreEqual(long.MaxValue, result.Remainders[0].BatchLimit);
            Assert.AreEqual(0L, result.Remainders[0].FirstMinute);
            Assert.AreEqual(long.MaxValue, result.Remainders[0].LastMinute);
            CollectionAssert.AreEqual(new[] { "Z-1", "Z-2" }, result.Remainders[0].ReturnIds);
        }

        [Test]
        public void CargoFitVerdictsGateEvaluation()
        {
            var unknown = VolleyballBallRepair.Evaluate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.IsFalse(unknown.HasPlan);
            Assert.AreEqual(0, unknown.FullBatches.Count);
            Assert.AreEqual(0, unknown.Remainders.Count);
            Assert.AreEqual(0, unknown.MissingFeatures.Count);

            var unknownBits = VolleyballBallRepair.Evaluate(
                (CargoFit.Feature)8, TypicalWorkshops(), TypicalFaultTypes(), TypicalReturns());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasPlan);

            var none = VolleyballBallRepair.Evaluate(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.Verdict);
            Assert.AreEqual(Status.Incompatible, none.State);
            Assert.IsFalse(none.HasPlan);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);

            var wrongFeature = VolleyballBallRepair.Evaluate(
                CargoFit.Feature.Refrigeration,
                TypicalWorkshops(), TypicalFaultTypes(), TypicalReturns());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, wrongFeature.Verdict);
            Assert.AreEqual(Status.Incompatible, wrongFeature.State);
            Assert.IsFalse(wrongFeature.HasPlan);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, wrongFeature.MissingFeatures);

            var compatibleExtra = VolleyballBallRepair.Evaluate(
                Pallets | CargoFit.Feature.LooseBulk,
                TypicalWorkshops(), TypicalFaultTypes(), TypicalReturns());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Partial, compatibleExtra.State);
            Assert.AreEqual(10L, compatibleExtra.TotalReturns);
            Assert.AreEqual(2L, compatibleExtra.TotalFullBatches);
            Assert.AreEqual(3L, compatibleExtra.TotalRemainderBatches);
        }

        [Test]
        public void RepeatsWithoutMutatingInputAndUsesOrdinalOrder()
        {
            var ws = TypicalWorkshops();
            var ft = TypicalFaultTypes();
            var rt = TypicalReturns();
            var origWs = (Workshop[])ws.Clone();
            var origFt = (FaultType[])ft.Clone();
            var origRt = (BallReturn[])rt.Clone();

            var first = VolleyballBallRepair.Evaluate(Pallets, ws, ft, rt);
            var second = VolleyballBallRepair.Evaluate(Pallets, ws, ft, rt);

            var revWs = (Workshop[])ws.Clone();
            var revFt = (FaultType[])ft.Clone();
            var revRt = (BallReturn[])rt.Clone();
            Array.Reverse(revWs);
            Array.Reverse(revFt);
            Array.Reverse(revRt);
            var third = VolleyballBallRepair.Evaluate(Pallets, revWs, revFt, revRt);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalReturns, second.TotalReturns);
            Assert.AreEqual(first.FullBatches.Count, third.FullBatches.Count);
            Assert.AreEqual(first.Remainders.Count, third.Remainders.Count);
            for (int i = 0; i < first.FullBatches.Count; i++)
            {
                CollectionAssert.AreEqual(first.FullBatches[i].ReturnIds, second.FullBatches[i].ReturnIds);
                CollectionAssert.AreEqual(first.FullBatches[i].ReturnIds, third.FullBatches[i].ReturnIds);
            }
            for (int i = 0; i < first.Remainders.Count; i++)
            {
                CollectionAssert.AreEqual(first.Remainders[i].ReturnIds, second.Remainders[i].ReturnIds);
                CollectionAssert.AreEqual(first.Remainders[i].ReturnIds, third.Remainders[i].ReturnIds);
            }

            CollectionAssert.AreEqual(origWs, ws);
            CollectionAssert.AreEqual(origFt, ft);
            CollectionAssert.AreEqual(origRt, rt);

            var ordinal = VolleyballBallRepair.Evaluate(
                Pallets,
                new[] { new Workshop("ws-a", 2L), new Workshop("WS-A", 2L) },
                new[] { new FaultType("seam") },
                new[]
                {
                    new BallReturn("a-1", "WS-A", "seam", 10L),
                    new BallReturn("B-1", "WS-A", "seam", 10L),
                    new BallReturn("A-1", "WS-A", "seam", 10L),
                    new BallReturn("z-1", "ws-a", "seam", 5L)
                });
            Assert.AreEqual(Status.Partial, ordinal.State);
            Assert.AreEqual("WS-A", ordinal.FullBatches[0].WorkshopId);
            CollectionAssert.AreEqual(new[] { "A-1", "B-1" }, ordinal.FullBatches[0].ReturnIds);
            Assert.AreEqual("WS-A", ordinal.Remainders[0].WorkshopId);
            CollectionAssert.AreEqual(new[] { "a-1" }, ordinal.Remainders[0].ReturnIds);
            Assert.AreEqual("ws-a", ordinal.Remainders[1].WorkshopId);
            CollectionAssert.AreEqual(new[] { "z-1" }, ordinal.Remainders[1].ReturnIds);
        }
    }
}
