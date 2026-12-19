using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DairyHaulProbe;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: simulation minutes for game mechanics.
    public class B8709Tests
    {
        private const CargoFit.Feature Ready = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
        private static readonly long[] NoReadings = Array.Empty<long>();

        [Test]
        public void TypicalRunListsExceededGapsAndLargest()
        {
            // Course [100, 160), allowed gap 10. Readings at 100, 118, 130, 150.
            // Gaps: [100,118)=18 exceeded, [118,130)=12 exceeded, [130,150)=20 exceeded, [150,160)=10 not.
            var result = Evaluate(Ready, 100, 160, 10, new long[] { 100, 118, 130, 150 });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsTrue(result.Result.HasValue);
            var gaps = result.Result.Value.ExceededGaps;
            Assert.AreEqual(3, gaps.Count);
            Assert.AreEqual(100, gaps[0].From);
            Assert.AreEqual(118, gaps[0].Until);
            Assert.AreEqual(18, gaps[0].Minutes);
            Assert.AreEqual(118, gaps[1].From);
            Assert.AreEqual(130, gaps[1].Until);
            Assert.AreEqual(12, gaps[1].Minutes);
            Assert.AreEqual(130, gaps[2].From);
            Assert.AreEqual(150, gaps[2].Until);
            Assert.AreEqual(20, gaps[2].Minutes);
            Assert.AreEqual(130, result.Result.Value.LargestGap.From);
            Assert.AreEqual(150, result.Result.Value.LargestGap.Until);
            Assert.AreEqual(20, result.Result.Value.LargestGap.Minutes);
            Assert.AreEqual(10, result.Result.Value.MaxGapMinutes);
        }

        [Test]
        public void BoundaryNoReadingsWholeCourseIsOneGap()
        {
            var result = Evaluate(Ready, 0, 90, 120, NoReadings);
            Assert.AreEqual(Outcome.Feasible, result.Status);
            Assert.AreEqual(0, result.Result.Value.ExceededGaps.Count);
            Assert.AreEqual(0, result.Result.Value.LargestGap.From);
            Assert.AreEqual(90, result.Result.Value.LargestGap.Until);
            Assert.AreEqual(90, result.Result.Value.LargestGap.Minutes);

            var exceeded = Evaluate(Ready, 0, 90, 89, NoReadings);
            Assert.AreEqual(Outcome.Infeasible, exceeded.Status);
            Assert.AreEqual(1, exceeded.Result.Value.ExceededGaps.Count);
            Assert.AreEqual(90, exceeded.Result.Value.ExceededGaps[0].Minutes);
        }

        [Test]
        public void BoundaryGapExactlyAtLimitIsNotExceeded()
        {
            // Gap of exactly the allowed length stays feasible; largest gap is reported anyway.
            // Gaps [10,25) and [25,40), both exactly 15: tie keeps the earliest.
            var result = Evaluate(Ready, 10, 40, 15, new long[] { 25 });
            Assert.AreEqual(Outcome.Feasible, result.Status);
            Assert.AreEqual(0, result.Result.Value.ExceededGaps.Count);
            Assert.AreEqual(10, result.Result.Value.LargestGap.From);
            Assert.AreEqual(25, result.Result.Value.LargestGap.Until);
            Assert.AreEqual(15, result.Result.Value.LargestGap.Minutes);
        }

        [Test]
        public void ReadingsOutsideWindowDoNotSplitButMustNotGoBackwards()
        {
            // 5 is before the course, 200 at/after its end: both ignored for gaps.
            // Gaps [50,60)=10 and [60,80)=20; the largest is the closing one.
            var clipped = Evaluate(Ready, 50, 80, 100, new long[] { 5, 60, 200 });
            Assert.AreEqual(Outcome.Feasible, clipped.Status);
            Assert.AreEqual(0, clipped.Result.Value.ExceededGaps.Count);
            Assert.AreEqual(60, clipped.Result.Value.LargestGap.From);
            Assert.AreEqual(80, clipped.Result.Value.LargestGap.Until);
            Assert.AreEqual(20, clipped.Result.Value.LargestGap.Minutes);

            // Equal timestamps are allowed; a strictly earlier one is rejected.
            Assert.AreEqual(Outcome.Feasible, Evaluate(Ready, 0, 10, 5, new long[] { 3, 3, 7 }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Ready, 0, 10, 5, new long[] { 7, 3 }).Status);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(1, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        [TestCase(6, CargoFit.Verdict.Incompatible)]
        public void EquipmentFirst(int? mask, CargoFit.Verdict expected)
        {
            var result = Evaluate((CargoFit.Feature?)mask, 0, 10, 5, NoReadings);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Result);
        }

        [TestCase(-1, 10, 5)]
        [TestCase(10, 10, 5)]
        [TestCase(12, 10, 5)]
        [TestCase(0, -1, 5)]
        [TestCase(0, 10, -1)]
        public void BadCourseRange(long from, long until, long maxGap)
        {
            var result = Evaluate(Ready, from, until, maxGap, NoReadings);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void NullReadingsAreInvalidData()
        {
            var result = Evaluate(Ready, 0, 10, 5, null);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void RepeatabilityKeepsInputsAndResult()
        {
            var readings = new long[] { 100, 118, 130, 150 };
            var copy = (long[])readings.Clone();
            var first = Evaluate(Ready, 100, 160, 10, readings);
            var second = Evaluate(Ready, 100, 160, 10, readings);
            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Result.HasValue, second.Result.HasValue);
            Assert.AreEqual(first.Result.Value.LargestGap.Minutes, second.Result.Value.LargestGap.Minutes);
            Assert.AreEqual(first.Result.Value.ExceededGaps.Count, second.Result.Value.ExceededGaps.Count);
            CollectionAssert.AreEqual(copy, readings);
        }
    }
}
