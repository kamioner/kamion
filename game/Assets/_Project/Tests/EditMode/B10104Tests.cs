using System;
using Game.Gameplay;
using NUnit.Framework;
using TapeCuts = Game.Gameplay.HandballTapeCuts;
using Roll = Game.Gameplay.HandballTapeCuts.Roll;
using Spec = Game.Gameplay.HandballTapeCuts.Spec;

namespace Game.Tests.EditMode
{
    // B-10104: fictional Podlasie handball tournament data, all lengths in mm (WORKING_VALUE).
    public sealed class B10104Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        // Fictional goal-line tape segment 20000 mm (WORKING_VALUE).
        private const long LineSegmentMm = 20000L;
        private const long WorkingKerfMm = 40L;

        [Test]
        public void TypicalScenarioComputesWholeSegmentsTotalsAndShortage()
        {
            var spec = new Spec(LineSegmentMm, WorkingKerfMm, 7L);
            var rolls = new[]
            {
                // Usable = 90000 - 1500 - 1000 = 87500 mm
                // 4 segments need 4*20000 + 3*40 = 80120 mm (waste 7380 mm)
                new Roll("ROLKA-B", 90000L, 1500L, 1000L),
                // Usable = 20500 - 250 - 250 = 20000 mm
                // 1 segment needs 20000 mm, 0 kerfs (ends flush on edge)
                new Roll("ROLKA-A", 20500L, 250L, 250L),
                // Usable = 25000 - 3000 - 2500 = 19500 mm (< 20000 mm -> 0 segments)
                new Roll("ROLKA-C", 25000L, 3000L, 2500L)
            };

            var result = TapeCuts.Evaluate(Pallets, spec, rolls);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(TapeCuts.Status.Shortage, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(7L, result.RequiredSegments);
            Assert.AreEqual(5L, result.TotalSegments);
            Assert.AreEqual(2L, result.MissingSegments);
            Assert.AreEqual(0L, result.SurplusSegments);
            Assert.AreEqual(8500L, result.TotalDamagedLengthMm);
            Assert.AreEqual(127000L, result.TotalUsableLengthMm);
            Assert.AreEqual(100120L, result.TotalUsedLengthMm);
            Assert.AreEqual(26880L, result.TotalWasteLengthMm);
            Assert.AreEqual(3, result.ByRoll.Count);

            // Ordered by ordinal ID: ROLKA-A, ROLKA-B, ROLKA-C
            var rA = result.ByRoll[0];
            Assert.AreEqual("ROLKA-A", rA.RollId);
            Assert.AreEqual(20000L, rA.UsableLengthMm);
            Assert.AreEqual(1L, rA.SegmentCount);
            Assert.AreEqual(0L, rA.KerfCount);
            Assert.AreEqual(20000L, rA.UsedLengthMm);
            Assert.AreEqual(0L, rA.WasteLengthMm);
            Assert.IsTrue(rA.EndsOnRollEdge);

            var rB = result.ByRoll[1];
            Assert.AreEqual("ROLKA-B", rB.RollId);
            Assert.AreEqual(87500L, rB.UsableLengthMm);
            Assert.AreEqual(4L, rB.SegmentCount);
            Assert.AreEqual(3L, rB.KerfCount);
            Assert.AreEqual(80120L, rB.UsedLengthMm);
            Assert.AreEqual(7380L, rB.WasteLengthMm);
            Assert.IsFalse(rB.EndsOnRollEdge);

            var rC = result.ByRoll[2];
            Assert.AreEqual("ROLKA-C", rC.RollId);
            Assert.AreEqual(19500L, rC.UsableLengthMm);
            Assert.AreEqual(0L, rC.SegmentCount);
            Assert.AreEqual(0L, rC.KerfCount);
            Assert.AreEqual(0L, rC.UsedLengthMm);
            Assert.AreEqual(19500L, rC.WasteLengthMm);
            Assert.IsFalse(rC.EndsOnRollEdge);
        }

        [Test]
        public void BoundaryLastSegmentEndsFlushOnRollEdgeWithoutTrailingKerf()
        {
            // 3 segments with kerf only between them: 3 * 20000 + 2 * 40 = 60080 mm
            long exactThreeMm = 3L * LineSegmentMm + 2L * WorkingKerfMm;
            var spec = new Spec(LineSegmentMm, WorkingKerfMm, 6L);
            var rolls = new[]
            {
                // Exact fit: ends flush on usable roll edge (no trailing kerf needed)
                new Roll("EXACT", exactThreeMm + 1200L, 700L, 500L),
                // 1 mm shorter than exactThreeMm: drops from 3 to 2 segments
                new Roll("MINUS-1", exactThreeMm - 1L, 0L, 0L),
                // 1 segment exact fit with damaged ends equal to 0
                new Roll("SINGLE-EXACT", LineSegmentMm, 0L, 0L),
                new Roll("FULLY-DAMAGED", 5000L, 2000L, 3000L)
            };

            var result = TapeCuts.Evaluate(Pallets, spec, rolls);

            Assert.AreEqual(TapeCuts.Status.Complete, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(6L, result.TotalSegments);
            Assert.AreEqual(0L, result.MissingSegments);
            Assert.AreEqual(0L, result.SurplusSegments);

            var exact = result.ByRoll[0];
            Assert.AreEqual("EXACT", exact.RollId);
            Assert.AreEqual(exactThreeMm, exact.UsableLengthMm);
            Assert.AreEqual(3L, exact.SegmentCount);
            Assert.AreEqual(2L, exact.KerfCount);
            Assert.AreEqual(exactThreeMm, exact.UsedLengthMm);
            Assert.AreEqual(0L, exact.WasteLengthMm);
            Assert.IsTrue(exact.EndsOnRollEdge);

            var fullyDamaged = result.ByRoll[1];
            Assert.AreEqual("FULLY-DAMAGED", fullyDamaged.RollId);
            Assert.AreEqual(0L, fullyDamaged.UsableLengthMm);
            Assert.AreEqual(0L, fullyDamaged.SegmentCount);
            Assert.AreEqual(0L, fullyDamaged.KerfCount);
            Assert.AreEqual(0L, fullyDamaged.UsedLengthMm);
            Assert.AreEqual(0L, fullyDamaged.WasteLengthMm);
            Assert.IsFalse(fullyDamaged.EndsOnRollEdge);

            var minusOne = result.ByRoll[2];
            Assert.AreEqual("MINUS-1", minusOne.RollId);
            Assert.AreEqual(2L, minusOne.SegmentCount);
            Assert.AreEqual(1L, minusOne.KerfCount);
            Assert.AreEqual(2L * LineSegmentMm + WorkingKerfMm, minusOne.UsedLengthMm);
            Assert.AreEqual(LineSegmentMm + WorkingKerfMm - 1L, minusOne.WasteLengthMm);
            Assert.IsFalse(minusOne.EndsOnRollEdge);

            var singleExact = result.ByRoll[3];
            Assert.AreEqual("SINGLE-EXACT", singleExact.RollId);
            Assert.AreEqual(1L, singleExact.SegmentCount);
            Assert.AreEqual(0L, singleExact.KerfCount);
            Assert.AreEqual(LineSegmentMm, singleExact.UsedLengthMm);
            Assert.AreEqual(0L, singleExact.WasteLengthMm);
            Assert.IsTrue(singleExact.EndsOnRollEdge);
        }

        [Test]
        public void ZeroKerfSurplusAndEmptyRollsWorkCorrectly()
        {
            var zeroKerfSpec = new Spec(25000L, 0L, 3L);
            var rolls = new[]
            {
                new Roll("R-ZERO", 100000L, 0L, 0L)
            };

            var surplus = TapeCuts.Evaluate(Pallets, zeroKerfSpec, rolls);
            Assert.AreEqual(TapeCuts.Status.Complete, surplus.State);
            Assert.AreEqual(4L, surplus.TotalSegments);
            Assert.AreEqual(0L, surplus.MissingSegments);
            Assert.AreEqual(1L, surplus.SurplusSegments);
            Assert.AreEqual(3L, surplus.ByRoll[0].KerfCount);
            Assert.AreEqual(100000L, surplus.ByRoll[0].UsedLengthMm);
            Assert.AreEqual(0L, surplus.ByRoll[0].WasteLengthMm);
            Assert.IsTrue(surplus.ByRoll[0].EndsOnRollEdge);

            var emptyNeed = TapeCuts.Evaluate(Pallets, new Spec(25000L, 10L, 0L), Array.Empty<Roll>());
            Assert.AreEqual(TapeCuts.Status.Complete, emptyNeed.State);
            Assert.AreEqual(0L, emptyNeed.TotalSegments);
            Assert.AreEqual(0L, emptyNeed.MissingSegments);
            Assert.AreEqual(0, emptyNeed.ByRoll.Count);

            var emptyShort = TapeCuts.Evaluate(Pallets, new Spec(25000L, 10L, 2L), Array.Empty<Roll>());
            Assert.AreEqual(TapeCuts.Status.Shortage, emptyShort.State);
            Assert.AreEqual(0L, emptyShort.TotalSegments);
            Assert.AreEqual(2L, emptyShort.MissingSegments);
            Assert.AreEqual(0, emptyShort.ByRoll.Count);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = TapeCuts.Evaluate(null, new Spec(0L, -1L, -1L), null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.AreEqual(TapeCuts.Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasPlan);
            Assert.AreEqual(0, unknownNull.ByRoll.Count);

            var unknownBits = TapeCuts.Evaluate((CargoFit.Feature)16, new Spec(0L, -1L, -1L), null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(0, unknownBits.MissingFeatures.Count);
            Assert.AreEqual(TapeCuts.Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasPlan);

            var incompatibleNone = TapeCuts.Evaluate(CargoFit.Feature.None, new Spec(0L, -1L, -1L), null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleNone.MissingFeatures);
            Assert.AreEqual(TapeCuts.Status.Incompatible, incompatibleNone.State);
            Assert.IsFalse(incompatibleNone.HasPlan);
            Assert.AreEqual(0, incompatibleNone.ByRoll.Count);

            var incompatibleBulk = TapeCuts.Evaluate(CargoFit.Feature.LooseBulk, new Spec(0L, -1L, -1L), null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleBulk.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleBulk.MissingFeatures);
            Assert.AreEqual(TapeCuts.Status.Incompatible, incompatibleBulk.State);
            Assert.IsFalse(incompatibleBulk.HasPlan);

            var compatibleExtra = TapeCuts.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                new Spec(LineSegmentMm, WorkingKerfMm, 1L),
                new[] { new Roll("R-1", LineSegmentMm, 0L, 0L) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(0, compatibleExtra.MissingFeatures.Count);
            Assert.AreEqual(TapeCuts.Status.Complete, compatibleExtra.State);
            Assert.IsTrue(compatibleExtra.HasPlan);
            Assert.AreEqual(1L, compatibleExtra.TotalSegments);
        }

        [Test]
        public void RejectsInvalidIdsRangesAndOverflows()
        {
            var validSpec = new Spec(LineSegmentMm, WorkingKerfMm, 1L);
            var validRolls = new[] { new Roll("R-1", 60000L, 0L, 0L) };

            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, validSpec, null).State);
            Assert.IsFalse(TapeCuts.Evaluate(Pallets, validSpec, null).HasPlan);

            // Spec ranges
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, new Spec(0L, 0L, 1L), validRolls).State);
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, new Spec(-5L, 0L, 1L), validRolls).State);
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, new Spec(100L, -1L, 1L), validRolls).State);
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, new Spec(100L, 0L, -1L), validRolls).State);

            // Roll IDs
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll(null, 60000L, 0L, 0L) }).State);
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("   ", 60000L, 0L, 0L) }).State);
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll(" R-1", 60000L, 0L, 0L) }).State);
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-1 ", 60000L, 0L, 0L) }).State);
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, validSpec,
                new[]
                {
                    new Roll("R-1", 60000L, 0L, 0L),
                    new Roll("R-1", 70000L, 0L, 0L)
                }).State);

            // Roll lengths
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-NEG", -1L, 0L, 0L) }).State);
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-DS", 100L, -1L, 0L) }).State);
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-DE", 100L, 0L, -1L) }).State);
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-OVER-DMG", 100L, 60L, 41L) }).State);

            // Overflow on damaged sum
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-DMG-OVF", long.MaxValue, long.MaxValue, 1L) }).State);

            // Overflow on total usable length across rolls
            Assert.AreEqual(TapeCuts.Status.InvalidData, TapeCuts.Evaluate(Pallets, validSpec,
                new[]
                {
                    new Roll("R-A", long.MaxValue, 0L, 0L),
                    new Roll("R-B", 1L, 0L, 0L)
                }).State);

            // Large segment + kerf exceeding long.MaxValue must still yield 1 whole segment safely
            var hugeSpec = new Spec(long.MaxValue - 10L, 20L, 1L);
            var hugeRoll = new[] { new Roll("R-HUGE", long.MaxValue, 0L, 0L) };
            var hugeResult = TapeCuts.Evaluate(Pallets, hugeSpec, hugeRoll);
            Assert.AreEqual(TapeCuts.Status.Complete, hugeResult.State);
            Assert.AreEqual(1L, hugeResult.TotalSegments);
            Assert.AreEqual(0L, hugeResult.ByRoll[0].KerfCount);
            Assert.AreEqual(long.MaxValue - 10L, hugeResult.ByRoll[0].UsedLengthMm);
            Assert.AreEqual(10L, hugeResult.ByRoll[0].WasteLengthMm);
            Assert.IsFalse(hugeResult.ByRoll[0].EndsOnRollEdge);
        }

        [Test]
        public void RepeatedCallsAndPermutationsAreDeterministicWithoutMutatingInputs()
        {
            var spec = new Spec(LineSegmentMm, WorkingKerfMm, 4L);
            var orderA = new[]
            {
                new Roll("r-low", 41000L, 500L, 400L),
                new Roll("R-CAP", 20500L, 250L, 250L),
                new Roll("R-2", 22000L, 1000L, 1000L)
            };
            var orderB = new[] { orderA[2], orderA[0], orderA[1] };
            var snapshot = (Roll[])orderA.Clone();

            var first = TapeCuts.Evaluate(Pallets, spec, orderA);
            var second = TapeCuts.Evaluate(Pallets, spec, orderA);
            var permuted = TapeCuts.Evaluate(Pallets, spec, orderB);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.State, permuted.State);
            Assert.AreEqual(first.TotalSegments, second.TotalSegments);
            Assert.AreEqual(first.TotalSegments, permuted.TotalSegments);
            Assert.AreEqual(first.MissingSegments, permuted.MissingSegments);
            Assert.AreEqual(first.TotalUsedLengthMm, permuted.TotalUsedLengthMm);
            Assert.AreEqual(first.TotalWasteLengthMm, permuted.TotalWasteLengthMm);
            Assert.AreEqual(first.ByRoll.Count, permuted.ByRoll.Count);

            // Ordinal order: "R-2" < "R-CAP" < "r-low"
            Assert.AreEqual("R-2", first.ByRoll[0].RollId);
            Assert.AreEqual("R-CAP", first.ByRoll[1].RollId);
            Assert.AreEqual("r-low", first.ByRoll[2].RollId);

            for (int i = 0; i < first.ByRoll.Count; i++)
            {
                Assert.AreEqual(first.ByRoll[i].RollId, second.ByRoll[i].RollId);
                Assert.AreEqual(first.ByRoll[i].RollId, permuted.ByRoll[i].RollId);
                Assert.AreEqual(first.ByRoll[i].SegmentCount, permuted.ByRoll[i].SegmentCount);
                Assert.AreEqual(first.ByRoll[i].UsedLengthMm, permuted.ByRoll[i].UsedLengthMm);
                Assert.AreEqual(first.ByRoll[i].WasteLengthMm, permuted.ByRoll[i].WasteLengthMm);
                Assert.AreEqual(first.ByRoll[i].EndsOnRollEdge, permuted.ByRoll[i].EndsOnRollEdge);
            }

            CollectionAssert.AreEqual(snapshot, orderA);
        }
    }
}
