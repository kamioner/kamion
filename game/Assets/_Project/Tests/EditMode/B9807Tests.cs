using System;
using Game.Gameplay;
using NUnit.Framework;
using LineTape = Game.Gameplay.VolleyballLineTape;
using Roll = Game.Gameplay.VolleyballLineTape.Roll;
using Spec = Game.Gameplay.VolleyballLineTape.Spec;

namespace Game.Tests.EditMode
{
    // B-9807: fictional tournament scenario data, all lengths in mm (WORKING_VALUE).
    public sealed class B9807Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        // Standard volleyball court perimeter = 2 * (18000 + 9000) = 54000 mm (WORKING_VALUE).
        private const long CourtPerimeterMm = 54000L;
        private const long WorkingKerfMm = 50L;

        [Test]
        public void TypicalScenarioComputesWholePerimetersTotalsAndShortage()
        {
            var spec = new Spec(CourtPerimeterMm, WorkingKerfMm, 5L);
            var rolls = new[]
            {
                // Usable = 120000 - 1500 - 1000 = 117500 mm
                // 2 perimeters need 2*54000 + 1*50 = 108050 mm (waste 9450 mm)
                new Roll("ROLKA-B", 120000L, 1500L, 1000L),
                // Usable = 55000 - 500 - 500 = 54000 mm
                // 1 perimeter needs 54000 mm, 0 kerfs (ends flush on edge)
                new Roll("ROLKA-A", 55000L, 500L, 500L),
                // Usable = 60000 - 4000 - 3000 = 53000 mm (< 54000 mm -> 0 perimeters)
                new Roll("ROLKA-C", 60000L, 4000L, 3000L)
            };

            var result = LineTape.Evaluate(Pallets, spec, rolls);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(LineTape.Status.Shortage, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(5L, result.RequiredPerimeters);
            Assert.AreEqual(3L, result.TotalPerimeters);
            Assert.AreEqual(2L, result.MissingPerimeters);
            Assert.AreEqual(0L, result.SurplusPerimeters);
            Assert.AreEqual(10500L, result.TotalDamagedLengthMm);
            Assert.AreEqual(224500L, result.TotalUsableLengthMm);
            Assert.AreEqual(162050L, result.TotalUsedLengthMm);
            Assert.AreEqual(62450L, result.TotalWasteLengthMm);
            Assert.AreEqual(3, result.ByRoll.Count);

            // Ordered by ordinal ID: ROLKA-A, ROLKA-B, ROLKA-C
            var rA = result.ByRoll[0];
            Assert.AreEqual("ROLKA-A", rA.RollId);
            Assert.AreEqual(54000L, rA.UsableLengthMm);
            Assert.AreEqual(1L, rA.PerimeterCount);
            Assert.AreEqual(0L, rA.KerfCount);
            Assert.AreEqual(54000L, rA.UsedLengthMm);
            Assert.AreEqual(0L, rA.WasteLengthMm);
            Assert.IsTrue(rA.EndsOnRollEdge);

            var rB = result.ByRoll[1];
            Assert.AreEqual("ROLKA-B", rB.RollId);
            Assert.AreEqual(117500L, rB.UsableLengthMm);
            Assert.AreEqual(2L, rB.PerimeterCount);
            Assert.AreEqual(1L, rB.KerfCount);
            Assert.AreEqual(108050L, rB.UsedLengthMm);
            Assert.AreEqual(9450L, rB.WasteLengthMm);
            Assert.IsFalse(rB.EndsOnRollEdge);

            var rC = result.ByRoll[2];
            Assert.AreEqual("ROLKA-C", rC.RollId);
            Assert.AreEqual(53000L, rC.UsableLengthMm);
            Assert.AreEqual(0L, rC.PerimeterCount);
            Assert.AreEqual(0L, rC.KerfCount);
            Assert.AreEqual(0L, rC.UsedLengthMm);
            Assert.AreEqual(53000L, rC.WasteLengthMm);
            Assert.IsFalse(rC.EndsOnRollEdge);
        }

        [Test]
        public void BoundaryLastPerimeterEndsFlushOnRollEdgeWithoutTrailingKerf()
        {
            // 3 perimeters with kerf only between them: 3 * 54000 + 2 * 50 = 162100 mm
            long exactThreeMm = 3L * CourtPerimeterMm + 2L * WorkingKerfMm;
            var spec = new Spec(CourtPerimeterMm, WorkingKerfMm, 6L);
            var rolls = new[]
            {
                // Exact fit: ends flush on usable roll edge (no trailing kerf needed)
                new Roll("EXACT", exactThreeMm + 1200L, 700L, 500L),
                // 1 mm shorter than exactThreeMm: drops from 3 to 2 perimeters
                new Roll("MINUS-1", exactThreeMm - 1L, 0L, 0L),
                // 1 perimeter exact fit with damaged ends equal to 0
                new Roll("SINGLE-EXACT", CourtPerimeterMm, 0L, 0L),
                // 0 mm kerf case: 108000 mm -> 2 perimeters, not applicable here; checked below
                new Roll("FULLY-DAMAGED", 5000L, 2000L, 3000L)
            };

            var result = LineTape.Evaluate(Pallets, spec, rolls);

            Assert.AreEqual(LineTape.Status.Complete, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(6L, result.TotalPerimeters);
            Assert.AreEqual(0L, result.MissingPerimeters);
            Assert.AreEqual(0L, result.SurplusPerimeters);

            var exact = result.ByRoll[0];
            Assert.AreEqual("EXACT", exact.RollId);
            Assert.AreEqual(exactThreeMm, exact.UsableLengthMm);
            Assert.AreEqual(3L, exact.PerimeterCount);
            Assert.AreEqual(2L, exact.KerfCount);
            Assert.AreEqual(exactThreeMm, exact.UsedLengthMm);
            Assert.AreEqual(0L, exact.WasteLengthMm);
            Assert.IsTrue(exact.EndsOnRollEdge);

            var fullyDamaged = result.ByRoll[1];
            Assert.AreEqual("FULLY-DAMAGED", fullyDamaged.RollId);
            Assert.AreEqual(0L, fullyDamaged.UsableLengthMm);
            Assert.AreEqual(0L, fullyDamaged.PerimeterCount);
            Assert.AreEqual(0L, fullyDamaged.KerfCount);
            Assert.AreEqual(0L, fullyDamaged.UsedLengthMm);
            Assert.AreEqual(0L, fullyDamaged.WasteLengthMm);
            Assert.IsFalse(fullyDamaged.EndsOnRollEdge);

            var minusOne = result.ByRoll[2];
            Assert.AreEqual("MINUS-1", minusOne.RollId);
            Assert.AreEqual(2L, minusOne.PerimeterCount);
            Assert.AreEqual(1L, minusOne.KerfCount);
            Assert.AreEqual(2L * CourtPerimeterMm + WorkingKerfMm, minusOne.UsedLengthMm);
            Assert.AreEqual(CourtPerimeterMm + WorkingKerfMm - 1L, minusOne.WasteLengthMm);
            Assert.IsFalse(minusOne.EndsOnRollEdge);

            var singleExact = result.ByRoll[3];
            Assert.AreEqual("SINGLE-EXACT", singleExact.RollId);
            Assert.AreEqual(1L, singleExact.PerimeterCount);
            Assert.AreEqual(0L, singleExact.KerfCount);
            Assert.AreEqual(CourtPerimeterMm, singleExact.UsedLengthMm);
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

            var surplus = LineTape.Evaluate(Pallets, zeroKerfSpec, rolls);
            Assert.AreEqual(LineTape.Status.Complete, surplus.State);
            Assert.AreEqual(4L, surplus.TotalPerimeters);
            Assert.AreEqual(0L, surplus.MissingPerimeters);
            Assert.AreEqual(1L, surplus.SurplusPerimeters);
            Assert.AreEqual(3L, surplus.ByRoll[0].KerfCount);
            Assert.AreEqual(100000L, surplus.ByRoll[0].UsedLengthMm);
            Assert.AreEqual(0L, surplus.ByRoll[0].WasteLengthMm);
            Assert.IsTrue(surplus.ByRoll[0].EndsOnRollEdge);

            var emptyNeed = LineTape.Evaluate(Pallets, new Spec(25000L, 10L, 0L), Array.Empty<Roll>());
            Assert.AreEqual(LineTape.Status.Complete, emptyNeed.State);
            Assert.AreEqual(0L, emptyNeed.TotalPerimeters);
            Assert.AreEqual(0L, emptyNeed.MissingPerimeters);
            Assert.AreEqual(0, emptyNeed.ByRoll.Count);

            var emptyShort = LineTape.Evaluate(Pallets, new Spec(25000L, 10L, 2L), Array.Empty<Roll>());
            Assert.AreEqual(LineTape.Status.Shortage, emptyShort.State);
            Assert.AreEqual(0L, emptyShort.TotalPerimeters);
            Assert.AreEqual(2L, emptyShort.MissingPerimeters);
            Assert.AreEqual(0, emptyShort.ByRoll.Count);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = LineTape.Evaluate(null, new Spec(0L, -1L, -1L), null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.AreEqual(LineTape.Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasPlan);
            Assert.AreEqual(0, unknownNull.ByRoll.Count);

            var unknownBits = LineTape.Evaluate((CargoFit.Feature)16, new Spec(0L, -1L, -1L), null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(0, unknownBits.MissingFeatures.Count);
            Assert.AreEqual(LineTape.Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasPlan);

            var incompatibleNone = LineTape.Evaluate(CargoFit.Feature.None, new Spec(0L, -1L, -1L), null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleNone.MissingFeatures);
            Assert.AreEqual(LineTape.Status.Incompatible, incompatibleNone.State);
            Assert.IsFalse(incompatibleNone.HasPlan);
            Assert.AreEqual(0, incompatibleNone.ByRoll.Count);

            var incompatibleBulk = LineTape.Evaluate(CargoFit.Feature.LooseBulk, new Spec(0L, -1L, -1L), null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleBulk.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleBulk.MissingFeatures);
            Assert.AreEqual(LineTape.Status.Incompatible, incompatibleBulk.State);
            Assert.IsFalse(incompatibleBulk.HasPlan);

            var compatibleExtra = LineTape.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                new Spec(CourtPerimeterMm, WorkingKerfMm, 1L),
                new[] { new Roll("R-1", CourtPerimeterMm, 0L, 0L) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(0, compatibleExtra.MissingFeatures.Count);
            Assert.AreEqual(LineTape.Status.Complete, compatibleExtra.State);
            Assert.IsTrue(compatibleExtra.HasPlan);
            Assert.AreEqual(1L, compatibleExtra.TotalPerimeters);
        }

        [Test]
        public void RejectsInvalidIdsRangesAndOverflows()
        {
            var validSpec = new Spec(CourtPerimeterMm, WorkingKerfMm, 1L);
            var validRolls = new[] { new Roll("R-1", 60000L, 0L, 0L) };

            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, validSpec, null).State);
            Assert.IsFalse(LineTape.Evaluate(Pallets, validSpec, null).HasPlan);

            // Spec ranges
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, new Spec(0L, 0L, 1L), validRolls).State);
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, new Spec(-5L, 0L, 1L), validRolls).State);
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, new Spec(100L, -1L, 1L), validRolls).State);
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, new Spec(100L, 0L, -1L), validRolls).State);

            // Roll IDs
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, validSpec,
                new[] { new Roll(null, 60000L, 0L, 0L) }).State);
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, validSpec,
                new[] { new Roll("   ", 60000L, 0L, 0L) }).State);
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, validSpec,
                new[] { new Roll(" R-1", 60000L, 0L, 0L) }).State);
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-1 ", 60000L, 0L, 0L) }).State);
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, validSpec,
                new[]
                {
                    new Roll("R-1", 60000L, 0L, 0L),
                    new Roll("R-1", 70000L, 0L, 0L)
                }).State);

            // Roll lengths
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-NEG", -1L, 0L, 0L) }).State);
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-DS", 100L, -1L, 0L) }).State);
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-DE", 100L, 0L, -1L) }).State);
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-OVER-DMG", 100L, 60L, 41L) }).State);

            // Overflow on damaged sum
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, validSpec,
                new[] { new Roll("R-DMG-OVF", long.MaxValue, long.MaxValue, 1L) }).State);

            // Overflow on total usable length across rolls
            Assert.AreEqual(LineTape.Status.InvalidData, LineTape.Evaluate(Pallets, validSpec,
                new[]
                {
                    new Roll("R-A", long.MaxValue, 0L, 0L),
                    new Roll("R-B", 1L, 0L, 0L)
                }).State);

            // Large perimeter + kerf exceeding long.MaxValue must still yield 1 whole perimeter safely
            var hugeSpec = new Spec(long.MaxValue - 10L, 20L, 1L);
            var hugeRoll = new[] { new Roll("R-HUGE", long.MaxValue, 0L, 0L) };
            var hugeResult = LineTape.Evaluate(Pallets, hugeSpec, hugeRoll);
            Assert.AreEqual(LineTape.Status.Complete, hugeResult.State);
            Assert.AreEqual(1L, hugeResult.TotalPerimeters);
            Assert.AreEqual(0L, hugeResult.ByRoll[0].KerfCount);
            Assert.AreEqual(long.MaxValue - 10L, hugeResult.ByRoll[0].UsedLengthMm);
            Assert.AreEqual(10L, hugeResult.ByRoll[0].WasteLengthMm);
            Assert.IsFalse(hugeResult.ByRoll[0].EndsOnRollEdge);
        }

        [Test]
        public void RepeatedCallsAndPermutationsAreDeterministicWithoutMutatingInputs()
        {
            var spec = new Spec(CourtPerimeterMm, WorkingKerfMm, 4L);
            var orderA = new[]
            {
                new Roll("r-low", 109000L, 500L, 400L),
                new Roll("R-CAP", 54500L, 250L, 250L),
                new Roll("R-2", 60000L, 1000L, 1000L)
            };
            var orderB = new[] { orderA[2], orderA[0], orderA[1] };
            var snapshot = (Roll[])orderA.Clone();

            var first = LineTape.Evaluate(Pallets, spec, orderA);
            var second = LineTape.Evaluate(Pallets, spec, orderA);
            var permuted = LineTape.Evaluate(Pallets, spec, orderB);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.State, permuted.State);
            Assert.AreEqual(first.TotalPerimeters, second.TotalPerimeters);
            Assert.AreEqual(first.TotalPerimeters, permuted.TotalPerimeters);
            Assert.AreEqual(first.MissingPerimeters, permuted.MissingPerimeters);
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
                Assert.AreEqual(first.ByRoll[i].PerimeterCount, permuted.ByRoll[i].PerimeterCount);
                Assert.AreEqual(first.ByRoll[i].UsedLengthMm, permuted.ByRoll[i].UsedLengthMm);
                Assert.AreEqual(first.ByRoll[i].WasteLengthMm, permuted.ByRoll[i].WasteLengthMm);
                Assert.AreEqual(first.ByRoll[i].EndsOnRollEdge, permuted.ByRoll[i].EndsOnRollEdge);
            }

            CollectionAssert.AreEqual(snapshot, orderA);
        }
    }
}
