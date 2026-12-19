using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Model = Game.Gameplay.DairyHaulMidnight;
using Rate = Game.Gameplay.DairyHaulMidnight.Rate;
using Run = Game.Gameplay.DairyHaulMidnight.Run;
using DayTotal = Game.Gameplay.DairyHaulMidnight.DayTotal;

namespace Game.Tests.EditMode
{
    // Fictional scenario data (WORKING_VALUE).
    public sealed class B8715Tests
    {
        private const CargoFit.Feature Required = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        [Test]
        public void TypicalScheduleSplitsAcrossMidnightWithExactTotalsAndChecksum()
        {
            var rates = new[]
            {
                new Rate("std", 12),
                new Rate("boost", 20),
                new Rate("shore", 0)
            };
            var runs = new[]
            {
                // Day 0: [1200, 1380) -> 180 min * 12 = 2160 gr
                new Run("r1", 1200, 1380, "std"),
                // Crosses midnight: Day 0 [1410, 1440) -> 30 min * 20 = 600 gr; Day 1 [1440, 1500) -> 60 min * 20 = 1200 gr
                new Run("r2", 1410, 1500, "boost"),
                // Touches r2 end on Day 1: [1500, 1560) -> 60 min * 0 = 0 gr
                new Run("r3", 1500, 1560, "shore"),
                // Day 2: [2880, 2910) -> 30 min * 12 = 360 gr
                new Run("r4", 2880, 2910, "std")
            };

            var result = Model.Calculate(Required, rates, runs);

            Assert.AreEqual(Model.Outcome.Calculated, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Output);

            var report = result.Output;
            Assert.AreEqual(4L, report.PeriodCount);
            Assert.AreEqual(3, report.Days.Count);

            AssertDay(report.Days[0], 0L, 210L, 2760L);
            AssertDay(report.Days[1], 1L, 120L, 1200L);
            AssertDay(report.Days[2], 2L, 30L, 360L);

            Assert.AreEqual(360L, report.TotalMinutes);
            Assert.AreEqual(4320L, report.TotalCostGrosze);
            Assert.AreEqual(360L, report.ChecksumMinutes);
            Assert.AreEqual(4320L, report.ChecksumCostGrosze);
            Assert.IsTrue(report.ChecksumValid);
        }

        [Test]
        public void RunEndingExactlyAtMidnightDoesNotCreateNextDayEntry()
        {
            var rates = new[] { new Rate("std", 10) };
            var runs = new[] { new Run("end-at-midnight", 1380, 1440, "std") };

            var result = Model.Calculate(Required, rates, runs);

            Assert.AreEqual(Model.Outcome.Calculated, result.Status);
            var report = result.Output;
            Assert.AreEqual(1, report.Days.Count);
            AssertDay(report.Days[0], 0L, 60L, 600L);
            Assert.AreEqual(60L, report.TotalMinutes);
            Assert.AreEqual(600L, report.TotalCostGrosze);
            Assert.IsTrue(report.ChecksumValid);

            var twoDays = Model.Calculate(Required, rates, new[] { new Run("span-two-midnights", 1410, 2880, "std") });
            Assert.AreEqual(Model.Outcome.Calculated, twoDays.Status);
            Assert.AreEqual(2, twoDays.Output.Days.Count);
            AssertDay(twoDays.Output.Days[0], 0L, 30L, 300L);
            AssertDay(twoDays.Output.Days[1], 1L, 1440L, 14400L);
            Assert.AreEqual(1470L, twoDays.Output.TotalMinutes);
            Assert.AreEqual(14700L, twoDays.Output.TotalCostGrosze);
            Assert.IsTrue(twoDays.Output.ChecksumValid);
        }

        [Test]
        public void MultiDayRunSplitsEverySimulationDay()
        {
            var rates = new[] { new Rate("night", 5) };
            // [1400, 4400): Day 0 -> 40, Day 1 -> 1440, Day 2 -> 1440, Day 3 -> 80
            var runs = new[] { new Run("long", 1400, 4400, "night") };

            var result = Model.Calculate(Required, rates, runs);

            Assert.AreEqual(Model.Outcome.Calculated, result.Status);
            var report = result.Output;
            Assert.AreEqual(4, report.Days.Count);
            AssertDay(report.Days[0], 0L, 40L, 200L);
            AssertDay(report.Days[1], 1L, 1440L, 7200L);
            AssertDay(report.Days[2], 2L, 1440L, 7200L);
            AssertDay(report.Days[3], 3L, 80L, 400L);
            Assert.AreEqual(3000L, report.TotalMinutes);
            Assert.AreEqual(15000L, report.TotalCostGrosze);
            Assert.IsTrue(report.ChecksumValid);
        }

        [Test]
        public void TouchingBoundaryIsAllowedWhileOverlapIsInfeasible()
        {
            var rates = new[] { new Rate("std", 8) };
            var touching = new[]
            {
                new Run("a", 1400, 1440, "std"),
                new Run("b", 1440, 1480, "std")
            };

            var ok = Model.Calculate(Required, rates, touching);
            Assert.AreEqual(Model.Outcome.Calculated, ok.Status);
            Assert.AreEqual(2, ok.Output.Days.Count);
            AssertDay(ok.Output.Days[0], 0L, 40L, 320L);
            AssertDay(ok.Output.Days[1], 1L, 40L, 320L);

            var overlap = new[]
            {
                new Run("r-b", 100, 200, "std"),
                new Run("r-a", 100, 150, "std")
            };

            var bad = Model.Calculate(Required, rates, overlap);
            Assert.AreEqual(Model.Outcome.Infeasible, bad.Status);
            Assert.IsNull(bad.Output);
            Assert.IsNotNull(bad.Error);
            StringAssert.Contains("r-a", bad.Error);
            StringAssert.Contains("r-b", bad.Error);
        }

        [Test]
        public void CargoFitVerdictsGateCalculationAndReturnNoOutput()
        {
            var rates = new[] { new Rate("std", 5) };
            var runs = new[] { new Run("r1", 0, 60, "std") };

            var unknownNull = Model.Calculate(null, rates, runs);
            Assert.AreEqual(Model.Outcome.Unknown, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);
            Assert.AreEqual(0, unknownNull.Missing.Count);

            var unknownBits = Model.Calculate((CargoFit.Feature)8, rates, runs);
            Assert.AreEqual(Model.Outcome.Unknown, unknownBits.Status);
            Assert.IsNull(unknownBits.Output);
            Assert.AreEqual(0, unknownBits.Missing.Count);

            var missingBoth = Model.Calculate(CargoFit.Feature.None, rates, runs);
            Assert.AreEqual(Model.Outcome.Incompatible, missingBoth.Status);
            Assert.IsNull(missingBoth.Output);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets, CargoFit.Feature.Refrigeration }, missingBoth.Missing);

            var missingRefrig = Model.Calculate(CargoFit.Feature.Pallets, rates, runs);
            Assert.AreEqual(Model.Outcome.Incompatible, missingRefrig.Status);
            Assert.IsNull(missingRefrig.Output);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Refrigeration }, missingRefrig.Missing);

            var missingPallets = Model.Calculate(CargoFit.Feature.Refrigeration, rates, runs);
            Assert.AreEqual(Model.Outcome.Incompatible, missingPallets.Status);
            Assert.IsNull(missingPallets.Output);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, missingPallets.Missing);

            var compatibleExtra = Model.Calculate(Required | CargoFit.Feature.LooseBulk, rates, runs);
            Assert.AreEqual(Model.Outcome.Calculated, compatibleExtra.Status);
            Assert.IsNotNull(compatibleExtra.Output);
            Assert.AreEqual(60L, compatibleExtra.Output.TotalMinutes);
            Assert.AreEqual(300L, compatibleExtra.Output.TotalCostGrosze);
        }

        [Test]
        public void RejectsInvalidDataWithoutThrowingOrReturningOutput()
        {
            var validRates = new[] { new Rate("std", 10) };
            var validRuns = new[] { new Run("r1", 0, 10, "std") };

            AssertInvalid(Model.Calculate(Required, null, validRuns));
            AssertInvalid(Model.Calculate(Required, validRates, null));
            AssertInvalid(Model.Calculate(Required, new[] { new Rate(" ", 10) }, validRuns));
            AssertInvalid(Model.Calculate(Required, new[] { new Rate(" std", 10) }, validRuns));
            AssertInvalid(Model.Calculate(Required, new[] { new Rate("std", -1) }, validRuns));
            AssertInvalid(Model.Calculate(Required, new[] { new Rate("std", 10), new Rate("std", 20) }, validRuns));
            AssertInvalid(Model.Calculate(Required, validRates, new[] { new Run("", 0, 10, "std") }));
            AssertInvalid(Model.Calculate(Required, validRates, new[] { new Run("r1 ", 0, 10, "std") }));
            AssertInvalid(Model.Calculate(Required, validRates, new[] { new Run("r1", 0, 10, "std"), new Run("r1", 20, 30, "std") }));
            AssertInvalid(Model.Calculate(Required, validRates, new[] { new Run("r1", 0, 10, "missing") }));
            AssertInvalid(Model.Calculate(Required, validRates, new[] { new Run("r1", -1, 10, "std") }));
            AssertInvalid(Model.Calculate(Required, validRates, new[] { new Run("r1", 10, 10, "std") }));
            AssertInvalid(Model.Calculate(Required, validRates, new[] { new Run("r1", 20, 10, "std") }));

            // Ordinal IDs are case-sensitive: "std" and "STD" are distinct valid rate IDs.
            var caseResult = Model.Calculate(
                Required,
                new[] { new Rate("std", 3), new Rate("STD", 7) },
                new[] { new Run("a", 0, 10, "std"), new Run("A", 10, 20, "STD") });
            Assert.AreEqual(Model.Outcome.Calculated, caseResult.Status);
            Assert.AreEqual(100L, caseResult.Output.TotalCostGrosze);
        }

        [Test]
        public void HandlesEmptyRunsAndHighMinuteBoundaryWithoutSpuriousOverflow()
        {
            var empty = Model.Calculate(Required, Array.Empty<Rate>(), Array.Empty<Run>());
            Assert.AreEqual(Model.Outcome.Calculated, empty.Status);
            Assert.AreEqual(0, empty.Output.Days.Count);
            Assert.AreEqual(0L, empty.Output.PeriodCount);
            Assert.AreEqual(0L, empty.Output.TotalMinutes);
            Assert.AreEqual(0L, empty.Output.TotalCostGrosze);
            Assert.IsTrue(empty.Output.ChecksumValid);

            long nearMaxStart = long.MaxValue - 10;
            var nearMax = Model.Calculate(
                Required,
                new[] { new Rate("std", 2) },
                new[] { new Run("tail", nearMaxStart, long.MaxValue, "std") });
            Assert.AreEqual(Model.Outcome.Calculated, nearMax.Status);
            Assert.AreEqual(10L, nearMax.Output.TotalMinutes);
            Assert.AreEqual(20L, nearMax.Output.TotalCostGrosze);
            Assert.IsTrue(nearMax.Output.ChecksumValid);
        }

        [Test]
        public void RejectsArithmeticOverflow()
        {
            var hugeRate = new[] { new Rate("huge", long.MaxValue) };
            Assert.Throws<OverflowException>(() =>
                Model.Calculate(Required, hugeRate, new[] { new Run("mul", 0, 2, "huge") }));

            var halfPlusOne = (long.MaxValue / 2) + 1;
            var addRates = new[] { new Rate("half", halfPlusOne) };
            Assert.Throws<OverflowException>(() =>
                Model.Calculate(Required, addRates, new[]
                {
                    new Run("d0", 0, 1, "half"),
                    new Run("d1", 1440, 1441, "half")
                }));
        }

        [Test]
        public void RepeatAndReorderedInputsProduceIdenticalResultWithoutMutation()
        {
            var rates = new[] { new Rate("std", 12), new Rate("boost", 20) };
            var runs = new[]
            {
                new Run("r2", 1410, 1500, "boost"),
                new Run("r1", 1200, 1380, "std"),
                new Run("r3", 2880, 2910, "std")
            };
            var runsCopy = runs.ToArray();
            var reversed = runs.Reverse().ToArray();

            var first = Model.Calculate(Required, rates, runs);
            var second = Model.Calculate(Required, rates, runs);
            var third = Model.Calculate(Required, rates, reversed);

            Assert.AreEqual(Model.Outcome.Calculated, first.Status);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Status, third.Status);
            CollectionAssert.AreEqual(first.Output.Days, second.Output.Days);
            CollectionAssert.AreEqual(first.Output.Days, third.Output.Days);
            Assert.AreEqual(first.Output.TotalMinutes, third.Output.TotalMinutes);
            Assert.AreEqual(first.Output.TotalCostGrosze, third.Output.TotalCostGrosze);
            Assert.AreEqual(first.Output.ChecksumMinutes, third.Output.ChecksumMinutes);
            Assert.AreEqual(first.Output.ChecksumCostGrosze, third.Output.ChecksumCostGrosze);
            CollectionAssert.AreEqual(runsCopy, runs);
        }

        private static void AssertDay(DayTotal actual, long dayIndex, long minutes, long costGrosze)
        {
            Assert.AreEqual(dayIndex, actual.DayIndex);
            Assert.AreEqual(minutes, actual.Minutes);
            Assert.AreEqual(costGrosze, actual.CostGrosze);
        }

        private static void AssertInvalid(Model.Result result)
        {
            Assert.AreEqual(Model.Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Output);
            Assert.IsFalse(string.IsNullOrEmpty(result.Error));
        }
    }
}
