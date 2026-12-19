using System;
using Game.Gameplay;
using NUnit.Framework;
using CanopyCuts = Game.Gameplay.MarketCanopyCuts;
using Roll = Game.Gameplay.MarketCanopyCuts.Roll;
using Spec = Game.Gameplay.MarketCanopyCuts.Spec;

namespace Game.Tests.EditMode
{
    // B-10303: fictional Podlasie Christmas market scenario data, all lengths in mm (WORKING_VALUE).
    public sealed class B10303Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        // Fictional stall canopy sheet width and cut kerf in mm (WORKING_VALUE).
        private const long SheetWidthMm = 3200L;
        private const long WorkingKerfMm = 15L;

        [Test]
        public void TypicalScenarioComputesWholeSheetsTotalsAndShortage()
        {
            var spec = new Spec(SheetWidthMm, WorkingKerfMm, 7L);
            var rolls = new[]
            {
                // Usable = 10500 - 400 - 300 = 9800 mm
                // 3 sheets need 3*3200 + 2*15 = 9630 mm (waste 170 mm)
                new Roll("DACH-B", 10500L, 400L, 300L),
                // Usable = 7215 - 500 - 300 = 6415 mm
                // 2 sheets need 2*3200 + 1*15 = 6415 mm (ends flush on edge, waste 0 mm)
                new Roll("DACH-A", 7215L, 500L, 300L),
                // Usable = 4000 - 600 - 300 = 3100 mm (< 3200 mm -> 0 sheets)
                new Roll("DACH-C", 4000L, 600L, 300L)
            };

            var result = CanopyCuts.Evaluate(Pallets, spec, rolls);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(CanopyCuts.Status.Shortage, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(7L, result.RequiredSheets);
            Assert.AreEqual(5L, result.TotalSheets);
            Assert.AreEqual(2L, result.MissingSheets);
            Assert.AreEqual(0L, result.SurplusSheets);
            Assert.AreEqual(3L, result.TotalKerfCount);
            Assert.AreEqual(2400L, result.TotalDamagedLengthMm);
            Assert.AreEqual(19315L, result.TotalUsableLengthMm);
            Assert.AreEqual(16045L, result.TotalUsedLengthMm);
            Assert.AreEqual(3270L, result.TotalWasteLengthMm);
            Assert.AreEqual(3, result.ByRoll.Count);

            // Ordered by ordinal ID: DACH-A, DACH-B, DACH-C
            var rA = result.ByRoll[0];
            Assert.AreEqual("DACH-A", rA.RollId);
            Assert.AreEqual(6415L, rA.UsableLengthMm);
            Assert.AreEqual(2L, rA.SheetCount);
            Assert.AreEqual(1L, rA.KerfCount);
            Assert.AreEqual(6415L, rA.UsedLengthMm);
            Assert.AreEqual(0L, rA.WasteLengthMm);
            Assert.IsTrue(rA.EndsOnRollEdge);

            var rB = result.ByRoll[1];
            Assert.AreEqual("DACH-B", rB.RollId);
            Assert.AreEqual(9800L, rB.UsableLengthMm);
            Assert.AreEqual(3L, rB.SheetCount);
            Assert.AreEqual(2L, rB.KerfCount);
            Assert.AreEqual(9630L, rB.UsedLengthMm);
            Assert.AreEqual(170L, rB.WasteLengthMm);
            Assert.IsFalse(rB.EndsOnRollEdge);

            var rC = result.ByRoll[2];
            Assert.AreEqual("DACH-C", rC.RollId);
            Assert.AreEqual(3100L, rC.UsableLengthMm);
            Assert.AreEqual(0L, rC.SheetCount);
            Assert.AreEqual(0L, rC.KerfCount);
            Assert.AreEqual(0L, rC.UsedLengthMm);
            Assert.AreEqual(3100L, rC.WasteLengthMm);
            Assert.IsFalse(rC.EndsOnRollEdge);
        }

        [Test]
        public void BoundaryLastSheetEndsFlushOnRollEdgeWithoutTrailingKerf()
        {
            // 3 sheets with kerf only between them: 3 * 3200 + 2 * 15 = 9630 mm
            long exactThreeMm = 3L * SheetWidthMm + 2L * WorkingKerfMm;
            var spec = new Spec(SheetWidthMm, WorkingKerfMm, 6L);
            var rolls = new[]
            {
                // Exact fit: last sheet ends flush on usable roll edge (no trailing kerf needed)
                new Roll("EXACT", exactThreeMm + 750L, 450L, 300L),
                // 1 mm shorter than exactThreeMm: drops from 3 to 2 sheets
                new Roll("MINUS-1", exactThreeMm - 1L, 0L, 0L),
                // 1 sheet exact fit with zero damaged ends
                new Roll("SINGLE-EXACT", SheetWidthMm, 0L, 0L),
                // Entire roll damaged -> 0 usable length, 0 sheets, not flush
                new Roll("FULLY-DAMAGED", 2000L, 1200L, 800L)
            };

            var result = CanopyCuts.Evaluate(Pallets, spec, rolls);

            Assert.AreEqual(CanopyCuts.Status.Complete, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(6L, result.TotalSheets);
            Assert.AreEqual(0L, result.MissingSheets);
            Assert.AreEqual(0L, result.SurplusSheets);
            Assert.AreEqual(3L, result.TotalKerfCount);

            var exact = result.ByRoll[0];
            Assert.AreEqual("EXACT", exact.RollId);
            Assert.AreEqual(exactThreeMm, exact.UsableLengthMm);
            Assert.AreEqual(3L, exact.SheetCount);
            Assert.AreEqual(2L, exact.KerfCount);
            Assert.AreEqual(exactThreeMm, exact.UsedLengthMm);
            Assert.AreEqual(0L, exact.WasteLengthMm);
            Assert.IsTrue(exact.EndsOnRollEdge);

            var fullyDamaged = result.ByRoll[1];
            Assert.AreEqual("FULLY-DAMAGED", fullyDamaged.RollId);
            Assert.AreEqual(0L, fullyDamaged.UsableLengthMm);
            Assert.AreEqual(0L, fullyDamaged.SheetCount);
            Assert.AreEqual(0L, fullyDamaged.KerfCount);
            Assert.AreEqual(0L, fullyDamaged.UsedLengthMm);
            Assert.AreEqual(0L, fullyDamaged.WasteLengthMm);
            Assert.IsFalse(fullyDamaged.EndsOnRollEdge);

            var minusOne = result.ByRoll[2];
            Assert.AreEqual("MINUS-1", minusOne.RollId);
            Assert.AreEqual(2L, minusOne.SheetCount);
            Assert.AreEqual(1L, minusOne.KerfCount);
            Assert.AreEqual(2L * SheetWidthMm + WorkingKerfMm, minusOne.UsedLengthMm);
            Assert.AreEqual(SheetWidthMm + WorkingKerfMm - 1L, minusOne.WasteLengthMm);
            Assert.IsFalse(minusOne.EndsOnRollEdge);

            var singleExact = result.ByRoll[3];
            Assert.AreEqual("SINGLE-EXACT", singleExact.RollId);
            Assert.AreEqual(1L, singleExact.SheetCount);
            Assert.AreEqual(0L, singleExact.KerfCount);
            Assert.AreEqual(SheetWidthMm, singleExact.UsedLengthMm);
            Assert.AreEqual(0L, singleExact.WasteLengthMm);
            Assert.IsTrue(singleExact.EndsOnRollEdge);
        }

        [Test]
        public void ZeroKerfSurplusAndEmptyRollsWorkCorrectly()
        {
            var zeroKerfSpec = new Spec(2500L, 0L, 3L);
            var rolls = new[]
            {
                new Roll("R-ZERO", 10000L, 0L, 0L)
            };

            var surplus = CanopyCuts.Evaluate(Pallets, zeroKerfSpec, rolls);
            Assert.AreEqual(CanopyCuts.Status.Complete, surplus.State);
            Assert.AreEqual(4L, surplus.TotalSheets);
            Assert.AreEqual(0L, surplus.MissingSheets);
            Assert.AreEqual(1L, surplus.SurplusSheets);
            Assert.AreEqual(3L, surplus.TotalKerfCount);
            Assert.AreEqual(3L, surplus.ByRoll[0].KerfCount);
            Assert.AreEqual(10000L, surplus.ByRoll[0].UsedLengthMm);
            Assert.AreEqual(0L, surplus.ByRoll[0].WasteLengthMm);
            Assert.IsTrue(surplus.ByRoll[0].EndsOnRollEdge);

            var emptyNeed = CanopyCuts.Evaluate(Pallets, new Spec(2500L, 10L, 0L), Array.Empty<Roll>());
            Assert.AreEqual(CanopyCuts.Status.Complete, emptyNeed.State);
            Assert.AreEqual(0L, emptyNeed.TotalSheets);
            Assert.AreEqual(0L, emptyNeed.MissingSheets);
            Assert.AreEqual(0, emptyNeed.ByRoll.Count);

            var emptyShort = CanopyCuts.Evaluate(Pallets, new Spec(2500L, 10L, 2L), Array.Empty<Roll>());
            Assert.AreEqual(CanopyCuts.Status.Shortage, emptyShort.State);
            Assert.AreEqual(0L, emptyShort.TotalSheets);
            Assert.AreEqual(2L, emptyShort.MissingSheets);
            Assert.AreEqual(0, emptyShort.ByRoll.Count);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = CanopyCuts.Evaluate(null, new Spec(0L, -1L, -1L), null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.AreEqual(CanopyCuts.Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasPlan);
            Assert.AreEqual(0, unknownNull.ByRoll.Count);

            var unknownBits = CanopyCuts.Evaluate((CargoFit.Feature)16, new Spec(0L, -1L, -1L), null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(0, unknownBits.MissingFeatures.Count);
            Assert.AreEqual(CanopyCuts.Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasPlan);

            var incompatibleNone = CanopyCuts.Evaluate(CargoFit.Feature.None, new Spec(0L, -1L, -1L), null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleNone.MissingFeatures);
            Assert.AreEqual(CanopyCuts.Status.Incompatible, incompatibleNone.State);
            Assert.IsFalse(incompatibleNone.HasPlan);
            Assert.AreEqual(0, incompatibleNone.ByRoll.Count);

            var incompatibleRefrig = CanopyCuts.Evaluate(CargoFit.Feature.Refrigeration, new Spec(0L, -1L, -1L), null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRefrig.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleRefrig.MissingFeatures);
            Assert.AreEqual(CanopyCuts.Status.Incompatible, incompatibleRefrig.State);
            Assert.IsFalse(incompatibleRefrig.HasPlan);

            var compatibleExtra = CanopyCuts.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                new Spec(SheetWidthMm, WorkingKerfMm, 1L),
                new[] { new Roll("R-1", SheetWidthMm, 0L, 0L) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(0, compatibleExtra.MissingFeatures.Count);
            Assert.AreEqual(CanopyCuts.Status.Complete, compatibleExtra.State);
            Assert.IsTrue(compatibleExtra.HasPlan);
            Assert.AreEqual(1L, compatibleExtra.TotalSheets);
        }

        [Test]
        public void RejectsInvalidIdsRangesAndOverflows()
        {
            var validSpec = new Spec(SheetWidthMm, WorkingKerfMm, 1L);
            var validRolls = new[] { new Roll("R-1", 4000L, 0L, 0L) };

            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, validSpec, null).State);
            Assert.IsFalse(CanopyCuts.Evaluate(Pallets, validSpec, null).HasPlan);

            // Spec ranges
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, new Spec(0L, 0L, 1L), validRolls).State);
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, new Spec(-5L, 0L, 1L), validRolls).State);
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, new Spec(100L, -1L, 1L), validRolls).State);
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, new Spec(100L, 0L, -1L), validRolls).State);

            // Roll IDs
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll(null, 4000L, 0L, 0L) }).State);
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("   ", 4000L, 0L, 0L) }).State);
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll(" R-1", 4000L, 0L, 0L) }).State);
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-1 ", 4000L, 0L, 0L) }).State);
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, validSpec,
                new[]
                {
                    new Roll("R-1", 4000L, 0L, 0L),
                    new Roll("R-1", 5000L, 0L, 0L)
                }).State);

            // Roll lengths
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-NEG", -1L, 0L, 0L) }).State);
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-DS", 100L, -1L, 0L) }).State);
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-DE", 100L, 0L, -1L) }).State);
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-OVER-DMG", 100L, 60L, 41L) }).State);

            // Overflow on damaged sum
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-DMG-OVF", long.MaxValue, long.MaxValue, 1L) }).State);

            // Overflow on total usable length across rolls
            Assert.AreEqual(CanopyCuts.Status.InvalidData, CanopyCuts.Evaluate(Pallets, validSpec,
                new[]
                {
                    new Roll("R-A", long.MaxValue, 0L, 0L),
                    new Roll("R-B", 1L, 0L, 0L)
                }).State);

            // Large sheet width + kerf exceeding long.MaxValue must still yield 1 whole sheet safely
            var hugeSpec = new Spec(long.MaxValue - 10L, 20L, 1L);
            var hugeRoll = new[] { new Roll("R-HUGE", long.MaxValue, 0L, 0L) };
            var hugeResult = CanopyCuts.Evaluate(Pallets, hugeSpec, hugeRoll);
            Assert.AreEqual(CanopyCuts.Status.Complete, hugeResult.State);
            Assert.AreEqual(1L, hugeResult.TotalSheets);
            Assert.AreEqual(0L, hugeResult.TotalKerfCount);
            Assert.AreEqual(0L, hugeResult.ByRoll[0].KerfCount);
            Assert.AreEqual(long.MaxValue - 10L, hugeResult.ByRoll[0].UsedLengthMm);
            Assert.AreEqual(10L, hugeResult.ByRoll[0].WasteLengthMm);
            Assert.IsFalse(hugeResult.ByRoll[0].EndsOnRollEdge);
        }

        [Test]
        public void RepeatedCallsAndPermutationsAreDeterministicWithoutMutatingInputs()
        {
            var spec = new Spec(SheetWidthMm, WorkingKerfMm, 4L);
            var orderA = new[]
            {
                new Roll("dach-low", 6600L, 100L, 85L),
                new Roll("DACH-CAP", 3500L, 150L, 150L),
                new Roll("DACH-2", 4000L, 200L, 200L)
            };
            var orderB = new[] { orderA[2], orderA[0], orderA[1] };
            var snapshot = (Roll[])orderA.Clone();

            var first = CanopyCuts.Evaluate(Pallets, spec, orderA);
            var second = CanopyCuts.Evaluate(Pallets, spec, orderA);
            var permuted = CanopyCuts.Evaluate(Pallets, spec, orderB);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.State, permuted.State);
            Assert.AreEqual(first.TotalSheets, second.TotalSheets);
            Assert.AreEqual(first.TotalSheets, permuted.TotalSheets);
            Assert.AreEqual(first.TotalKerfCount, permuted.TotalKerfCount);
            Assert.AreEqual(first.MissingSheets, permuted.MissingSheets);
            Assert.AreEqual(first.TotalUsedLengthMm, permuted.TotalUsedLengthMm);
            Assert.AreEqual(first.TotalWasteLengthMm, permuted.TotalWasteLengthMm);
            Assert.AreEqual(first.ByRoll.Count, permuted.ByRoll.Count);

            // Ordinal order: "DACH-2" < "DACH-CAP" < "dach-low"
            Assert.AreEqual("DACH-2", first.ByRoll[0].RollId);
            Assert.AreEqual("DACH-CAP", first.ByRoll[1].RollId);
            Assert.AreEqual("dach-low", first.ByRoll[2].RollId);

            for (int i = 0; i < first.ByRoll.Count; i++)
            {
                Assert.AreEqual(first.ByRoll[i].RollId, second.ByRoll[i].RollId);
                Assert.AreEqual(first.ByRoll[i].RollId, permuted.ByRoll[i].RollId);
                Assert.AreEqual(first.ByRoll[i].SheetCount, permuted.ByRoll[i].SheetCount);
                Assert.AreEqual(first.ByRoll[i].KerfCount, permuted.ByRoll[i].KerfCount);
                Assert.AreEqual(first.ByRoll[i].UsedLengthMm, permuted.ByRoll[i].UsedLengthMm);
                Assert.AreEqual(first.ByRoll[i].WasteLengthMm, permuted.ByRoll[i].WasteLengthMm);
                Assert.AreEqual(first.ByRoll[i].EndsOnRollEdge, permuted.ByRoll[i].EndsOnRollEdge);
            }

            CollectionAssert.AreEqual(snapshot, orderA);
        }
    }
}
