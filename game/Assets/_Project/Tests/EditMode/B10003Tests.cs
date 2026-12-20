using System;
using Game.Gameplay;
using NUnit.Framework;
using Pallet = Game.Gameplay.CurlingHackCut.Pallet;
using Status = Game.Gameplay.CurlingHackCut.Status;
using Strip = Game.Gameplay.CurlingHackCut.Strip;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie curling tournament hack-block strip cutting data (WORKING_VALUE).
    // All lengths in mm.
    public sealed class B10003Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Pallet[] TypicalPallets() => new[]
        {
            new Pallet("P-2"),
            new Pallet("P-1")
        };

        private static Strip[] TypicalStrips() => new[]
        {
            new Strip("L-3", "P-2", 800L, 0L, 50L),
            new Strip("L-1", "P-1", 1100L, 20L, 30L),
            new Strip("L-4", "P-2", 240L, 0L, 0L),
            new Strip("L-2", "P-1", 560L, 15L, 25L)
        };

        // Typical calculation (segmentLengthMm = 250, kerfMm = 3, requiredSegments = 10):
        //   L-1 (P-1): length 1100, damaged 50, usable 1050 -> 4 seg (4*250 + 3*3 = 1009), rem 41
        //   L-2 (P-1): length 560,  damaged 40, usable 520  -> 2 seg (2*250 + 1*3 = 503),  rem 17
        //   L-3 (P-2): length 800,  damaged 50, usable 750  -> 2 seg (2*250 + 1*3 = 503),  rem 247
        //   L-4 (P-2): length 240,  damaged 0,  usable 240  -> 0 seg,                      rem 240
        // Totals: length 2700, damaged 140, usable 2560, segments 8, cuts 5, kerf 15, used 2015, rem 545, missing 2.
        [Test]
        public void TypicalPalletsYieldExpectedSegmentsAndShortage()
        {
            var result = CurlingHackCut.Plan(
                Pallets, TypicalPallets(), TypicalStrips(), 250L, 3L, 10L);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Shortage, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.IsNull(result.Error);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(10L, result.RequiredSegments);
            Assert.AreEqual(250L, result.SegmentLengthMm);
            Assert.AreEqual(3L, result.KerfMm);
            Assert.AreEqual(4L, result.TotalStripCount);
            Assert.AreEqual(2700L, result.TotalLengthMm);
            Assert.AreEqual(140L, result.TotalDamagedMm);
            Assert.AreEqual(2560L, result.TotalUsableMm);
            Assert.AreEqual(8L, result.TotalSegments);
            Assert.AreEqual(5L, result.TotalCuts);
            Assert.AreEqual(2015L, result.TotalUsedMm);
            Assert.AreEqual(15L, result.TotalKerfLossMm);
            Assert.AreEqual(545L, result.TotalRemainderMm);
            Assert.AreEqual(2L, result.MissingToOrder);
            Assert.AreEqual(0L, result.SurplusSegments);
            Assert.AreEqual(
                result.TotalLengthMm,
                result.TotalDamagedMm + result.TotalUsedMm + result.TotalRemainderMm);
            Assert.AreEqual(
                result.TotalUsedMm,
                result.TotalSegments * result.SegmentLengthMm + result.TotalKerfLossMm);

            Assert.AreEqual(2, result.Pallets.Count);
            Assert.AreEqual("P-1", result.Pallets[0].PalletId);
            Assert.AreEqual(2L, result.Pallets[0].StripCount);
            Assert.AreEqual(1660L, result.Pallets[0].TotalLengthMm);
            Assert.AreEqual(90L, result.Pallets[0].TotalDamagedMm);
            Assert.AreEqual(1570L, result.Pallets[0].TotalUsableMm);
            Assert.AreEqual(6L, result.Pallets[0].TotalSegments);
            Assert.AreEqual(4L, result.Pallets[0].TotalCuts);
            Assert.AreEqual(1512L, result.Pallets[0].TotalUsedMm);
            Assert.AreEqual(12L, result.Pallets[0].TotalKerfLossMm);
            Assert.AreEqual(58L, result.Pallets[0].TotalRemainderMm);
            Assert.AreEqual(2, result.Pallets[0].Strips.Count);

            Assert.AreEqual("P-2", result.Pallets[1].PalletId);
            Assert.AreEqual(2L, result.Pallets[1].StripCount);
            Assert.AreEqual(1040L, result.Pallets[1].TotalLengthMm);
            Assert.AreEqual(50L, result.Pallets[1].TotalDamagedMm);
            Assert.AreEqual(990L, result.Pallets[1].TotalUsableMm);
            Assert.AreEqual(2L, result.Pallets[1].TotalSegments);
            Assert.AreEqual(1L, result.Pallets[1].TotalCuts);
            Assert.AreEqual(503L, result.Pallets[1].TotalUsedMm);
            Assert.AreEqual(3L, result.Pallets[1].TotalKerfLossMm);
            Assert.AreEqual(487L, result.Pallets[1].TotalRemainderMm);
            Assert.AreEqual(2, result.Pallets[1].Strips.Count);

            Assert.AreEqual(4, result.Strips.Count);
            Assert.AreEqual("L-1", result.Strips[0].StripId);
            Assert.AreEqual(4L, result.Strips[0].Segments);
            Assert.AreEqual(3L, result.Strips[0].Cuts);
            Assert.AreEqual(1009L, result.Strips[0].UsedMm);
            Assert.AreEqual(9L, result.Strips[0].KerfLossMm);
            Assert.AreEqual(41L, result.Strips[0].RemainderMm);
            Assert.IsFalse(result.Strips[0].EndsOnEdge);

            Assert.AreEqual("L-2", result.Strips[1].StripId);
            Assert.AreEqual(2L, result.Strips[1].Segments);
            Assert.AreEqual(1L, result.Strips[1].Cuts);
            Assert.AreEqual(503L, result.Strips[1].UsedMm);
            Assert.AreEqual(17L, result.Strips[1].RemainderMm);

            Assert.AreEqual("L-3", result.Strips[2].StripId);
            Assert.AreEqual(2L, result.Strips[2].Segments);
            Assert.AreEqual(1L, result.Strips[2].Cuts);
            Assert.AreEqual(503L, result.Strips[2].UsedMm);
            Assert.AreEqual(247L, result.Strips[2].RemainderMm);

            Assert.AreEqual("L-4", result.Strips[3].StripId);
            Assert.AreEqual(0L, result.Strips[3].Segments);
            Assert.AreEqual(0L, result.Strips[3].Cuts);
            Assert.AreEqual(0L, result.Strips[3].UsedMm);
            Assert.AreEqual(0L, result.Strips[3].KerfLossMm);
            Assert.AreEqual(240L, result.Strips[3].RemainderMm);

            var exact = CurlingHackCut.Plan(
                Pallets, TypicalPallets(), TypicalStrips(), 250L, 3L, 8L);
            Assert.AreEqual(Status.Fulfilled, exact.State);
            Assert.AreEqual(0L, exact.MissingToOrder);
            Assert.AreEqual(0L, exact.SurplusSegments);

            var surplus = CurlingHackCut.Plan(
                Pallets, TypicalPallets(), TypicalStrips(), 250L, 3L, 6L);
            Assert.AreEqual(Status.Fulfilled, surplus.State);
            Assert.AreEqual(0L, surplus.MissingToOrder);
            Assert.AreEqual(2L, surplus.SurplusSegments);
        }

        [Test]
        public void BoundaryLastSegmentEndsFlushOnStripEdge()
        {
            var pallets = new[] { new Pallet("P-edge") };
            var strips = new[]
            {
                new Strip("L-edge", "P-edge", 818L, 40L, 20L),       // usable 758 = 3*250 + 2*4
                new Strip("L-minus1", "P-edge", 817L, 40L, 20L),     // usable 757 -> 2 seg, rem 253
                new Strip("L-single", "P-edge", 280L, 10L, 20L),     // usable 250 = 1*250, 0 cuts
                new Strip("L-zero-usable", "P-edge", 120L, 70L, 50L) // usable 0 -> 0 seg
            };

            var result = CurlingHackCut.Plan(Pallets, pallets, strips, 250L, 4L, 6L);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Fulfilled, result.State);
            Assert.AreEqual(6L, result.TotalSegments);
            Assert.AreEqual(3L, result.TotalCuts);
            Assert.AreEqual(12L, result.TotalKerfLossMm);
            Assert.AreEqual(0L, result.MissingToOrder);
            Assert.AreEqual(0L, result.SurplusSegments);

            Assert.AreEqual("L-edge", result.Strips[0].StripId);
            Assert.AreEqual(758L, result.Strips[0].UsableMm);
            Assert.AreEqual(3L, result.Strips[0].Segments);
            Assert.AreEqual(2L, result.Strips[0].Cuts);
            Assert.AreEqual(8L, result.Strips[0].KerfLossMm);
            Assert.AreEqual(758L, result.Strips[0].UsedMm);
            Assert.AreEqual(0L, result.Strips[0].RemainderMm);
            Assert.IsTrue(result.Strips[0].EndsOnEdge);

            Assert.AreEqual("L-minus1", result.Strips[1].StripId);
            Assert.AreEqual(757L, result.Strips[1].UsableMm);
            Assert.AreEqual(2L, result.Strips[1].Segments);
            Assert.AreEqual(1L, result.Strips[1].Cuts);
            Assert.AreEqual(4L, result.Strips[1].KerfLossMm);
            Assert.AreEqual(504L, result.Strips[1].UsedMm);
            Assert.AreEqual(253L, result.Strips[1].RemainderMm);
            Assert.IsFalse(result.Strips[1].EndsOnEdge);

            Assert.AreEqual("L-single", result.Strips[2].StripId);
            Assert.AreEqual(250L, result.Strips[2].UsableMm);
            Assert.AreEqual(1L, result.Strips[2].Segments);
            Assert.AreEqual(0L, result.Strips[2].Cuts);
            Assert.AreEqual(0L, result.Strips[2].KerfLossMm);
            Assert.AreEqual(250L, result.Strips[2].UsedMm);
            Assert.AreEqual(0L, result.Strips[2].RemainderMm);
            Assert.IsTrue(result.Strips[2].EndsOnEdge);

            Assert.AreEqual("L-zero-usable", result.Strips[3].StripId);
            Assert.AreEqual(0L, result.Strips[3].UsableMm);
            Assert.AreEqual(0L, result.Strips[3].Segments);
            Assert.AreEqual(0L, result.Strips[3].Cuts);
            Assert.AreEqual(0L, result.Strips[3].UsedMm);
            Assert.AreEqual(0L, result.Strips[3].RemainderMm);
            Assert.IsFalse(result.Strips[3].EndsOnEdge);

            var zeroKerf = CurlingHackCut.Plan(
                Pallets,
                new[] { new Pallet("P-0") },
                new[] { new Strip("L-0", "P-0", 750L, 0L, 0L) },
                250L, 0L, 3L);
            Assert.AreEqual(Status.Fulfilled, zeroKerf.State);
            Assert.AreEqual(3L, zeroKerf.Strips[0].Segments);
            Assert.AreEqual(2L, zeroKerf.Strips[0].Cuts);
            Assert.AreEqual(0L, zeroKerf.Strips[0].KerfLossMm);
            Assert.AreEqual(750L, zeroKerf.Strips[0].UsedMm);
            Assert.AreEqual(0L, zeroKerf.Strips[0].RemainderMm);
            Assert.IsTrue(zeroKerf.Strips[0].EndsOnEdge);
        }

        [Test]
        public void EmptyInventoryAndEmptyPalletAreHandledClearly()
        {
            var emptyOk = CurlingHackCut.Plan(
                Pallets, new Pallet[0], new Strip[0], 250L, 3L, 0L);
            Assert.AreEqual(Status.Fulfilled, emptyOk.State);
            Assert.IsTrue(emptyOk.HasPlan);
            Assert.AreEqual(0L, emptyOk.TotalSegments);
            Assert.AreEqual(0L, emptyOk.MissingToOrder);

            var emptyShort = CurlingHackCut.Plan(
                Pallets, new Pallet[0], new Strip[0], 250L, 3L, 4L);
            Assert.AreEqual(Status.Shortage, emptyShort.State);
            Assert.IsTrue(emptyShort.HasPlan);
            Assert.AreEqual(0L, emptyShort.TotalSegments);
            Assert.AreEqual(4L, emptyShort.MissingToOrder);

            var withEmptyPallet = CurlingHackCut.Plan(
                Pallets,
                new[] { new Pallet("P-empty"), new Pallet("P-full") },
                new[] { new Strip("L-1", "P-full", 250L, 0L, 0L) },
                250L, 3L, 1L);
            Assert.AreEqual(Status.Fulfilled, withEmptyPallet.State);
            Assert.AreEqual(2, withEmptyPallet.Pallets.Count);
            Assert.AreEqual("P-empty", withEmptyPallet.Pallets[0].PalletId);
            Assert.AreEqual(0L, withEmptyPallet.Pallets[0].StripCount);
            Assert.AreEqual(0L, withEmptyPallet.Pallets[0].TotalSegments);
            Assert.AreEqual("P-full", withEmptyPallet.Pallets[1].PalletId);
            Assert.AreEqual(1L, withEmptyPallet.Pallets[1].TotalSegments);
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesRangesAndOverflow()
        {
            var pallets = TypicalPallets();
            var strips = TypicalStrips();

            AssertInvalid(CurlingHackCut.Plan(Pallets, null, strips, 250L, 3L, 1L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, null, 250L, 3L, 1L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, strips, 0L, 3L, 1L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, strips, -5L, 3L, 1L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, strips, 250L, -1L, 1L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, strips, 250L, 3L, -1L));

            AssertInvalid(CurlingHackCut.Plan(Pallets, new[] { new Pallet(null) }, new Strip[0], 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, new[] { new Pallet("") }, new Strip[0], 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, new[] { new Pallet(" ") }, new Strip[0], 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, new[] { new Pallet(" P-1") }, new Strip[0], 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, new[] { new Pallet("P-1 ") }, new Strip[0], 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, new[] { new Pallet("P-1"), new Pallet("P-1") }, new Strip[0], 250L, 3L, 0L));

            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, new[] { new Strip(null, "P-1", 500L, 0L, 0L) }, 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, new[] { new Strip(" ", "P-1", 500L, 0L, 0L) }, 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, new[] { new Strip("L-1 ", "P-1", 500L, 0L, 0L) }, 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, new[] { new Strip("L-1", "P-1", 500L, 0L, 0L), new Strip("L-1", "P-2", 500L, 0L, 0L) }, 250L, 3L, 0L));

            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, new[] { new Strip("L-1", null, 500L, 0L, 0L) }, 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, new[] { new Strip("L-1", "P-ghost", 500L, 0L, 0L) }, 250L, 3L, 0L));

            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, new[] { new Strip("L-1", "P-1", 0L, 0L, 0L) }, 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, new[] { new Strip("L-1", "P-1", -100L, 0L, 0L) }, 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, new[] { new Strip("L-1", "P-1", 500L, -1L, 0L) }, 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, new[] { new Strip("L-1", "P-1", 500L, 0L, -1L) }, 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, new[] { new Strip("L-1", "P-1", 500L, 300L, 201L) }, 250L, 3L, 0L));
            AssertInvalid(CurlingHackCut.Plan(Pallets, pallets, new[] { new Strip("L-1", "P-1", 500L, long.MaxValue, 1L) }, 250L, 3L, 0L));

            AssertInvalid(CurlingHackCut.Plan(
                Pallets,
                new[] { new Pallet("P-1") },
                new[]
                {
                    new Strip("L-1", "P-1", long.MaxValue / 2L + 1L, 0L, 0L),
                    new Strip("L-2", "P-1", long.MaxValue / 2L + 1L, 0L, 0L)
                },
                long.MaxValue / 2L + 1L, 0L, 1L));
        }

        [Test]
        public void CargoFitVerdictsGateEvaluation()
        {
            var unknown = CurlingHackCut.Plan(null, null, null, 0L, -1L, -1L);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.IsFalse(unknown.HasPlan);
            Assert.AreEqual(0, unknown.MissingFeatures.Count);
            Assert.AreEqual(0, unknown.Pallets.Count);
            Assert.AreEqual(0, unknown.Strips.Count);

            var unknownBits = CurlingHackCut.Plan(
                (CargoFit.Feature)8, TypicalPallets(), TypicalStrips(), 250L, 3L, 1L);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasPlan);

            var none = CurlingHackCut.Plan(CargoFit.Feature.None, null, null, 0L, -1L, -1L);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.Verdict);
            Assert.AreEqual(Status.Incompatible, none.State);
            Assert.IsFalse(none.HasPlan);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);

            var wrongFeature = CurlingHackCut.Plan(
                CargoFit.Feature.Refrigeration, TypicalPallets(), TypicalStrips(), 250L, 3L, 1L);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, wrongFeature.Verdict);
            Assert.AreEqual(Status.Incompatible, wrongFeature.State);
            Assert.IsFalse(wrongFeature.HasPlan);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, wrongFeature.MissingFeatures);

            var compatibleExtra = CurlingHackCut.Plan(
                Pallets | CargoFit.Feature.LooseBulk,
                TypicalPallets(), TypicalStrips(), 250L, 3L, 8L);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Fulfilled, compatibleExtra.State);
            Assert.IsTrue(compatibleExtra.HasPlan);
            Assert.AreEqual(8L, compatibleExtra.TotalSegments);
        }

        [Test]
        public void LargeLongValuesDoNotOverflowSegmentFormula()
        {
            long seg = long.MaxValue - 10L;
            var res = CurlingHackCut.Plan(
                Pallets,
                new[] { new Pallet("P-max") },
                new[] { new Strip("L-max", "P-max", long.MaxValue, 0L, 0L) },
                seg, 100L, 1L);
            Assert.AreEqual(Status.Fulfilled, res.State);
            Assert.AreEqual(1L, res.Strips[0].Segments);
            Assert.AreEqual(0L, res.Strips[0].Cuts);
            Assert.AreEqual(0L, res.Strips[0].KerfLossMm);
            Assert.AreEqual(seg, res.Strips[0].UsedMm);
            Assert.AreEqual(10L, res.Strips[0].RemainderMm);
            Assert.IsFalse(res.Strips[0].EndsOnEdge);

            var exactMax = CurlingHackCut.Plan(
                Pallets,
                new[] { new Pallet("P-max") },
                new[] { new Strip("L-max", "P-max", long.MaxValue, 0L, 0L) },
                long.MaxValue, long.MaxValue, 1L);
            Assert.AreEqual(Status.Fulfilled, exactMax.State);
            Assert.AreEqual(1L, exactMax.Strips[0].Segments);
            Assert.AreEqual(0L, exactMax.Strips[0].Cuts);
            Assert.AreEqual(long.MaxValue, exactMax.Strips[0].UsedMm);
            Assert.AreEqual(0L, exactMax.Strips[0].RemainderMm);
            Assert.IsTrue(exactMax.Strips[0].EndsOnEdge);
        }

        [Test]
        public void RepeatsWithoutMutatingInputAndUsesOrdinalOrder()
        {
            var pallets = TypicalPallets();
            var strips = TypicalStrips();
            var originalPallets = (Pallet[])pallets.Clone();
            var originalStrips = (Strip[])strips.Clone();

            var first = CurlingHackCut.Plan(Pallets, pallets, strips, 250L, 3L, 10L);
            var second = CurlingHackCut.Plan(Pallets, pallets, strips, 250L, 3L, 10L);

            var revPallets = (Pallet[])pallets.Clone();
            var revStrips = (Strip[])strips.Clone();
            Array.Reverse(revPallets);
            Array.Reverse(revStrips);
            var third = CurlingHackCut.Plan(Pallets, revPallets, revStrips, 250L, 3L, 10L);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalSegments, second.TotalSegments);
            Assert.AreEqual(first.MissingToOrder, third.MissingToOrder);
            CollectionAssert.AreEqual(first.Strips, second.Strips);
            CollectionAssert.AreEqual(first.Strips, third.Strips);
            CollectionAssert.AreEqual(originalPallets, pallets);
            CollectionAssert.AreEqual(originalStrips, strips);

            var ordinal = CurlingHackCut.Plan(
                Pallets,
                new[] { new Pallet("p-1"), new Pallet("P-1") },
                new[]
                {
                    new Strip("a-1", "p-1", 250L, 0L, 0L),
                    new Strip("L-1", "P-1", 250L, 0L, 0L)
                },
                250L, 3L, 2L);
            Assert.AreEqual("P-1", ordinal.Pallets[0].PalletId);
            Assert.AreEqual("p-1", ordinal.Pallets[1].PalletId);
            Assert.AreEqual("L-1", ordinal.Strips[0].StripId);
            Assert.AreEqual("a-1", ordinal.Strips[1].StripId);
        }

        private static void AssertInvalid(CurlingHackCut.Result result)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.IsFalse(result.HasPlan);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.Error));
            Assert.AreEqual(0, result.Pallets.Count);
            Assert.AreEqual(0, result.Strips.Count);
            Assert.AreEqual(0L, result.TotalSegments);
        }
    }
}
