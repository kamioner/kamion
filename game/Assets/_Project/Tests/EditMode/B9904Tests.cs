using System;
using Game.Gameplay;
using NUnit.Framework;
using Board = Game.Gameplay.FloorballBoardCuts.Board;
using Pallet = Game.Gameplay.FloorballBoardCuts.Pallet;
using Status = Game.Gameplay.FloorballBoardCuts.Status;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie floorball tournament board cutting data (WORKING_VALUE).
    // All lengths in mm.
    public sealed class B9904Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Pallet[] TypicalPallets() => new[]
        {
            new Pallet("P-2"),
            new Pallet("P-1")
        };

        private static Board[] TypicalBoards() => new[]
        {
            new Board("B-3", "P-2", 5000L, 0L, 200L),
            new Board("B-1", "P-1", 6200L, 100L, 80L),
            new Board("B-4", "P-2", 1900L, 0L, 0L),
            new Board("B-2", "P-1", 4150L, 50L, 60L)
        };

        [Test]
        public void TypicalPalletsYieldExpectedSegmentsAndShortage()
        {
            var result = FloorballBoardCuts.Plan(
                Pallets, TypicalPallets(), TypicalBoards(), 2000L, 4L, 10L);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Shortage, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.IsNull(result.Error);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(10L, result.RequiredSegments);
            Assert.AreEqual(2000L, result.SegmentLengthMm);
            Assert.AreEqual(4L, result.KerfMm);
            Assert.AreEqual(4L, result.TotalBoardCount);
            Assert.AreEqual(17250L, result.TotalLengthMm);
            Assert.AreEqual(490L, result.TotalDamagedMm);
            Assert.AreEqual(16760L, result.TotalUsableMm);
            Assert.AreEqual(7L, result.TotalSegments);
            Assert.AreEqual(4L, result.TotalCuts);
            Assert.AreEqual(16L, result.TotalKerfLossMm);
            Assert.AreEqual(2744L, result.TotalRemainderMm);
            Assert.AreEqual(3L, result.MissingToOrder);
            Assert.AreEqual(0L, result.SurplusSegments);
            Assert.AreEqual(
                result.TotalLengthMm,
                result.TotalDamagedMm + result.TotalSegments * result.SegmentLengthMm +
                result.TotalKerfLossMm + result.TotalRemainderMm);

            Assert.AreEqual(2, result.Pallets.Count);
            Assert.AreEqual("P-1", result.Pallets[0].PalletId);
            Assert.AreEqual(2L, result.Pallets[0].BoardCount);
            Assert.AreEqual(10350L, result.Pallets[0].TotalLengthMm);
            Assert.AreEqual(290L, result.Pallets[0].TotalDamagedMm);
            Assert.AreEqual(10060L, result.Pallets[0].TotalUsableMm);
            Assert.AreEqual(5L, result.Pallets[0].TotalSegments);
            Assert.AreEqual(3L, result.Pallets[0].TotalCuts);
            Assert.AreEqual(12L, result.Pallets[0].TotalKerfLossMm);
            Assert.AreEqual(48L, result.Pallets[0].TotalRemainderMm);
            Assert.AreEqual(2, result.Pallets[0].Boards.Count);

            Assert.AreEqual("P-2", result.Pallets[1].PalletId);
            Assert.AreEqual(2L, result.Pallets[1].BoardCount);
            Assert.AreEqual(6900L, result.Pallets[1].TotalLengthMm);
            Assert.AreEqual(200L, result.Pallets[1].TotalDamagedMm);
            Assert.AreEqual(6700L, result.Pallets[1].TotalUsableMm);
            Assert.AreEqual(2L, result.Pallets[1].TotalSegments);
            Assert.AreEqual(1L, result.Pallets[1].TotalCuts);
            Assert.AreEqual(4L, result.Pallets[1].TotalKerfLossMm);
            Assert.AreEqual(2696L, result.Pallets[1].TotalRemainderMm);
            Assert.AreEqual(2, result.Pallets[1].Boards.Count);

            Assert.AreEqual(4, result.Boards.Count);
            Assert.AreEqual("B-1", result.Boards[0].BoardId);
            Assert.AreEqual(3L, result.Boards[0].Segments);
            Assert.AreEqual(2L, result.Boards[0].Cuts);
            Assert.AreEqual(6008L, result.Boards[0].UsedMm);
            Assert.AreEqual(8L, result.Boards[0].KerfLossMm);
            Assert.AreEqual(12L, result.Boards[0].RemainderMm);
            Assert.IsFalse(result.Boards[0].EndsOnEdge);

            Assert.AreEqual("B-2", result.Boards[1].BoardId);
            Assert.AreEqual(2L, result.Boards[1].Segments);
            Assert.AreEqual(1L, result.Boards[1].Cuts);
            Assert.AreEqual(4004L, result.Boards[1].UsedMm);
            Assert.AreEqual(36L, result.Boards[1].RemainderMm);

            Assert.AreEqual("B-3", result.Boards[2].BoardId);
            Assert.AreEqual(2L, result.Boards[2].Segments);
            Assert.AreEqual(1L, result.Boards[2].Cuts);
            Assert.AreEqual(4004L, result.Boards[2].UsedMm);
            Assert.AreEqual(796L, result.Boards[2].RemainderMm);

            Assert.AreEqual("B-4", result.Boards[3].BoardId);
            Assert.AreEqual(0L, result.Boards[3].Segments);
            Assert.AreEqual(0L, result.Boards[3].Cuts);
            Assert.AreEqual(0L, result.Boards[3].UsedMm);
            Assert.AreEqual(0L, result.Boards[3].KerfLossMm);
            Assert.AreEqual(1900L, result.Boards[3].RemainderMm);

            var exact = FloorballBoardCuts.Plan(
                Pallets, TypicalPallets(), TypicalBoards(), 2000L, 4L, 7L);
            Assert.AreEqual(Status.Fulfilled, exact.State);
            Assert.AreEqual(0L, exact.MissingToOrder);
            Assert.AreEqual(0L, exact.SurplusSegments);

            var surplus = FloorballBoardCuts.Plan(
                Pallets, TypicalPallets(), TypicalBoards(), 2000L, 4L, 5L);
            Assert.AreEqual(Status.Fulfilled, surplus.State);
            Assert.AreEqual(0L, surplus.MissingToOrder);
            Assert.AreEqual(2L, surplus.SurplusSegments);
        }

        [Test]
        public void BoundaryLastSegmentEndsFlushOnBoardEdge()
        {
            var pallets = new[] { new Pallet("P-edge") };
            var boards = new[]
            {
                new Board("B-edge", "P-edge", 6150L, 100L, 44L),
                new Board("B-minus1", "P-edge", 6149L, 100L, 44L),
                new Board("B-single", "P-edge", 2050L, 25L, 25L),
                new Board("B-zero-usable", "P-edge", 400L, 250L, 150L)
            };

            var result = FloorballBoardCuts.Plan(Pallets, pallets, boards, 2000L, 3L, 6L);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Fulfilled, result.State);
            Assert.AreEqual(6L, result.TotalSegments);
            Assert.AreEqual(3L, result.TotalCuts);
            Assert.AreEqual(9L, result.TotalKerfLossMm);
            Assert.AreEqual(0L, result.MissingToOrder);
            Assert.AreEqual(0L, result.SurplusSegments);

            Assert.AreEqual("B-edge", result.Boards[0].BoardId);
            Assert.AreEqual(6006L, result.Boards[0].UsableMm);
            Assert.AreEqual(3L, result.Boards[0].Segments);
            Assert.AreEqual(2L, result.Boards[0].Cuts);
            Assert.AreEqual(6L, result.Boards[0].KerfLossMm);
            Assert.AreEqual(6006L, result.Boards[0].UsedMm);
            Assert.AreEqual(0L, result.Boards[0].RemainderMm);
            Assert.IsTrue(result.Boards[0].EndsOnEdge);

            Assert.AreEqual("B-minus1", result.Boards[1].BoardId);
            Assert.AreEqual(6005L, result.Boards[1].UsableMm);
            Assert.AreEqual(2L, result.Boards[1].Segments);
            Assert.AreEqual(1L, result.Boards[1].Cuts);
            Assert.AreEqual(3L, result.Boards[1].KerfLossMm);
            Assert.AreEqual(4003L, result.Boards[1].UsedMm);
            Assert.AreEqual(2002L, result.Boards[1].RemainderMm);
            Assert.IsFalse(result.Boards[1].EndsOnEdge);

            Assert.AreEqual("B-single", result.Boards[2].BoardId);
            Assert.AreEqual(2000L, result.Boards[2].UsableMm);
            Assert.AreEqual(1L, result.Boards[2].Segments);
            Assert.AreEqual(0L, result.Boards[2].Cuts);
            Assert.AreEqual(0L, result.Boards[2].KerfLossMm);
            Assert.AreEqual(2000L, result.Boards[2].UsedMm);
            Assert.AreEqual(0L, result.Boards[2].RemainderMm);
            Assert.IsTrue(result.Boards[2].EndsOnEdge);

            Assert.AreEqual("B-zero-usable", result.Boards[3].BoardId);
            Assert.AreEqual(0L, result.Boards[3].UsableMm);
            Assert.AreEqual(0L, result.Boards[3].Segments);
            Assert.AreEqual(0L, result.Boards[3].Cuts);
            Assert.AreEqual(0L, result.Boards[3].RemainderMm);
            Assert.IsFalse(result.Boards[3].EndsOnEdge);

            var zeroKerf = FloorballBoardCuts.Plan(
                Pallets,
                new[] { new Pallet("P-0") },
                new[] { new Board("B-0", "P-0", 6000L, 0L, 0L) },
                2000L, 0L, 3L);
            Assert.AreEqual(Status.Fulfilled, zeroKerf.State);
            Assert.AreEqual(3L, zeroKerf.Boards[0].Segments);
            Assert.AreEqual(2L, zeroKerf.Boards[0].Cuts);
            Assert.AreEqual(0L, zeroKerf.Boards[0].KerfLossMm);
            Assert.AreEqual(0L, zeroKerf.Boards[0].RemainderMm);
            Assert.IsTrue(zeroKerf.Boards[0].EndsOnEdge);
        }

        [Test]
        public void EmptyInventoryAndEmptyPalletAreHandledClearly()
        {
            var emptyOk = FloorballBoardCuts.Plan(
                Pallets, new Pallet[0], new Board[0], 2000L, 3L, 0L);
            Assert.AreEqual(Status.Fulfilled, emptyOk.State);
            Assert.IsTrue(emptyOk.HasPlan);
            Assert.AreEqual(0L, emptyOk.TotalSegments);
            Assert.AreEqual(0L, emptyOk.MissingToOrder);

            var emptyShort = FloorballBoardCuts.Plan(
                Pallets, new Pallet[0], new Board[0], 2000L, 3L, 4L);
            Assert.AreEqual(Status.Shortage, emptyShort.State);
            Assert.IsTrue(emptyShort.HasPlan);
            Assert.AreEqual(0L, emptyShort.TotalSegments);
            Assert.AreEqual(4L, emptyShort.MissingToOrder);

            var withEmptyPallet = FloorballBoardCuts.Plan(
                Pallets,
                new[] { new Pallet("P-empty"), new Pallet("P-full") },
                new[] { new Board("B-1", "P-full", 2000L, 0L, 0L) },
                2000L, 3L, 1L);
            Assert.AreEqual(Status.Fulfilled, withEmptyPallet.State);
            Assert.AreEqual(2, withEmptyPallet.Pallets.Count);
            Assert.AreEqual("P-empty", withEmptyPallet.Pallets[0].PalletId);
            Assert.AreEqual(0L, withEmptyPallet.Pallets[0].BoardCount);
            Assert.AreEqual(0L, withEmptyPallet.Pallets[0].TotalSegments);
            Assert.AreEqual("P-full", withEmptyPallet.Pallets[1].PalletId);
            Assert.AreEqual(1L, withEmptyPallet.Pallets[1].TotalSegments);
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesRangesAndOverflow()
        {
            var pallets = TypicalPallets();
            var boards = TypicalBoards();

            AssertInvalid(FloorballBoardCuts.Plan(Pallets, null, boards, 2000L, 4L, 1L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, null, 2000L, 4L, 1L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, boards, 0L, 4L, 1L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, boards, -5L, 4L, 1L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, boards, 2000L, -1L, 1L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, boards, 2000L, 4L, -1L));

            AssertInvalid(FloorballBoardCuts.Plan(Pallets, new[] { new Pallet(null) }, new Board[0], 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, new[] { new Pallet("") }, new Board[0], 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, new[] { new Pallet(" ") }, new Board[0], 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, new[] { new Pallet(" P-1") }, new Board[0], 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, new[] { new Pallet("P-1 ") }, new Board[0], 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, new[] { new Pallet("P-1"), new Pallet("P-1") }, new Board[0], 2000L, 4L, 0L));

            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, new[] { new Board(null, "P-1", 3000L, 0L, 0L) }, 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, new[] { new Board(" ", "P-1", 3000L, 0L, 0L) }, 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, new[] { new Board("B-1 ", "P-1", 3000L, 0L, 0L) }, 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, new[] { new Board("B-1", "P-1", 3000L, 0L, 0L), new Board("B-1", "P-2", 3000L, 0L, 0L) }, 2000L, 4L, 0L));

            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, new[] { new Board("B-1", null, 3000L, 0L, 0L) }, 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, new[] { new Board("B-1", "P-ghost", 3000L, 0L, 0L) }, 2000L, 4L, 0L));

            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, new[] { new Board("B-1", "P-1", 0L, 0L, 0L) }, 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, new[] { new Board("B-1", "P-1", -100L, 0L, 0L) }, 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, new[] { new Board("B-1", "P-1", 1000L, -1L, 0L) }, 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, new[] { new Board("B-1", "P-1", 1000L, 0L, -1L) }, 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, new[] { new Board("B-1", "P-1", 1000L, 600L, 401L) }, 2000L, 4L, 0L));
            AssertInvalid(FloorballBoardCuts.Plan(Pallets, pallets, new[] { new Board("B-1", "P-1", 1000L, long.MaxValue, 1L) }, 2000L, 4L, 0L));

            AssertInvalid(FloorballBoardCuts.Plan(
                Pallets,
                new[] { new Pallet("P-1") },
                new[]
                {
                    new Board("B-1", "P-1", long.MaxValue / 2L + 1L, 0L, 0L),
                    new Board("B-2", "P-1", long.MaxValue / 2L + 1L, 0L, 0L)
                },
                long.MaxValue / 2L + 1L, 0L, 1L));
        }

        [Test]
        public void CargoFitVerdictsGateEvaluation()
        {
            var unknown = FloorballBoardCuts.Plan(null, null, null, 0L, -1L, -1L);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.IsFalse(unknown.HasPlan);
            Assert.AreEqual(0, unknown.MissingFeatures.Count);
            Assert.AreEqual(0, unknown.Pallets.Count);
            Assert.AreEqual(0, unknown.Boards.Count);

            var unknownBits = FloorballBoardCuts.Plan(
                (CargoFit.Feature)8, TypicalPallets(), TypicalBoards(), 2000L, 4L, 1L);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasPlan);

            var none = FloorballBoardCuts.Plan(CargoFit.Feature.None, null, null, 0L, -1L, -1L);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.Verdict);
            Assert.AreEqual(Status.Incompatible, none.State);
            Assert.IsFalse(none.HasPlan);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);

            var wrongFeature = FloorballBoardCuts.Plan(
                CargoFit.Feature.Refrigeration, TypicalPallets(), TypicalBoards(), 2000L, 4L, 1L);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, wrongFeature.Verdict);
            Assert.AreEqual(Status.Incompatible, wrongFeature.State);
            Assert.IsFalse(wrongFeature.HasPlan);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, wrongFeature.MissingFeatures);

            var compatibleExtra = FloorballBoardCuts.Plan(
                Pallets | CargoFit.Feature.LooseBulk,
                TypicalPallets(), TypicalBoards(), 2000L, 4L, 7L);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Fulfilled, compatibleExtra.State);
            Assert.IsTrue(compatibleExtra.HasPlan);
            Assert.AreEqual(7L, compatibleExtra.TotalSegments);
        }

        [Test]
        public void LargeLongValuesDoNotOverflowSegmentFormula()
        {
            long seg = long.MaxValue - 10L;
            var res = FloorballBoardCuts.Plan(
                Pallets,
                new[] { new Pallet("P-max") },
                new[] { new Board("B-max", "P-max", long.MaxValue, 0L, 0L) },
                seg, 100L, 1L);
            Assert.AreEqual(Status.Fulfilled, res.State);
            Assert.AreEqual(1L, res.Boards[0].Segments);
            Assert.AreEqual(0L, res.Boards[0].Cuts);
            Assert.AreEqual(0L, res.Boards[0].KerfLossMm);
            Assert.AreEqual(seg, res.Boards[0].UsedMm);
            Assert.AreEqual(10L, res.Boards[0].RemainderMm);
            Assert.IsFalse(res.Boards[0].EndsOnEdge);

            var exactMax = FloorballBoardCuts.Plan(
                Pallets,
                new[] { new Pallet("P-max") },
                new[] { new Board("B-max", "P-max", long.MaxValue, 0L, 0L) },
                long.MaxValue, long.MaxValue, 1L);
            Assert.AreEqual(Status.Fulfilled, exactMax.State);
            Assert.AreEqual(1L, exactMax.Boards[0].Segments);
            Assert.AreEqual(0L, exactMax.Boards[0].Cuts);
            Assert.AreEqual(long.MaxValue, exactMax.Boards[0].UsedMm);
            Assert.AreEqual(0L, exactMax.Boards[0].RemainderMm);
            Assert.IsTrue(exactMax.Boards[0].EndsOnEdge);
        }

        [Test]
        public void RepeatsWithoutMutatingInputAndUsesOrdinalOrder()
        {
            var pallets = TypicalPallets();
            var boards = TypicalBoards();
            var originalPallets = (Pallet[])pallets.Clone();
            var originalBoards = (Board[])boards.Clone();

            var first = FloorballBoardCuts.Plan(Pallets, pallets, boards, 2000L, 4L, 10L);
            var second = FloorballBoardCuts.Plan(Pallets, pallets, boards, 2000L, 4L, 10L);

            var revPallets = (Pallet[])pallets.Clone();
            var revBoards = (Board[])boards.Clone();
            Array.Reverse(revPallets);
            Array.Reverse(revBoards);
            var third = FloorballBoardCuts.Plan(Pallets, revPallets, revBoards, 2000L, 4L, 10L);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalSegments, second.TotalSegments);
            Assert.AreEqual(first.MissingToOrder, third.MissingToOrder);
            CollectionAssert.AreEqual(first.Boards, second.Boards);
            CollectionAssert.AreEqual(first.Boards, third.Boards);
            CollectionAssert.AreEqual(originalPallets, pallets);
            CollectionAssert.AreEqual(originalBoards, boards);

            var ordinal = FloorballBoardCuts.Plan(
                Pallets,
                new[] { new Pallet("p-1"), new Pallet("P-1") },
                new[]
                {
                    new Board("a-1", "p-1", 2000L, 0L, 0L),
                    new Board("B-1", "P-1", 2000L, 0L, 0L)
                },
                2000L, 3L, 2L);
            Assert.AreEqual("P-1", ordinal.Pallets[0].PalletId);
            Assert.AreEqual("p-1", ordinal.Pallets[1].PalletId);
            Assert.AreEqual("B-1", ordinal.Boards[0].BoardId);
            Assert.AreEqual("a-1", ordinal.Boards[1].BoardId);
        }

        private static void AssertInvalid(FloorballBoardCuts.Result result)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.IsFalse(result.HasPlan);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.Error));
            Assert.AreEqual(0, result.Pallets.Count);
            Assert.AreEqual(0, result.Boards.Count);
            Assert.AreEqual(0L, result.TotalSegments);
        }
    }
}
