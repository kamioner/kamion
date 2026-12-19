using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Exposure = Game.Gameplay.DairyHaulExposure;
using Period = Game.Gameplay.DairyHaulExposure.Period;

namespace Game.Tests.EditMode
{
    // Fictional dairy haul scenario data (WORKING_VALUE).
    public sealed class B8710Tests
    {
        private const CargoFit.Feature Required =
            CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        [Test]
        public void TypicalExposureSumsOutsideMinutesAndFindsFirstExceedance()
        {
            // Norm [2.0 C, 6.0 C], total limit 10 full minutes outside norm.
            var periods = new[]
            {
                new Period("p1", 0, 15, 40),
                new Period("p2", 15, 21, 75),
                new Period("p3", 21, 25, 20),
                new Period("p4", 25, 31, 15),
                new Period("p5", 31, 35, 60),
                new Period("p6", 35, 38, 80)
            };

            var res = Exposure.Evaluate(Required, 20, 60, 10, periods);

            Assert.AreEqual(Exposure.Outcome.LimitExceeded, res.Status);
            Assert.AreEqual(0, res.Missing.Count);
            Assert.IsNotNull(res.Output);

            var o = res.Output;
            Assert.AreEqual(38L, o.TotalDurationMinutes);
            Assert.AreEqual(23L, o.TotalWithinMinutes);
            Assert.AreEqual(15L, o.TotalOutsideMinutes);
            Assert.AreEqual(6L, o.MinutesBelowNorm);
            Assert.AreEqual(9L, o.MinutesAboveNorm);
            Assert.AreEqual(3, o.OutsidePeriodCount);
            Assert.AreEqual(10L, o.LimitMinutes);
            Assert.AreEqual(5L, o.ExcessOverLimitMinutes);
            Assert.AreEqual(30L, o.FirstExceededMinute);
            Assert.AreEqual("p4", o.FirstExceededPeriodId);
            Assert.AreEqual(6, o.Periods.Count);

            Assert.AreEqual(new[] { "p1", "p2", "p3", "p4", "p5", "p6" },
                o.Periods.Select(p => p.Id).ToArray());
            Assert.AreEqual(Exposure.Zone.Within, o.Periods[0].Zone);
            Assert.AreEqual(0L, o.Periods[0].CumulativeOutsideMinutes);
            Assert.AreEqual(Exposure.Zone.Above, o.Periods[1].Zone);
            Assert.AreEqual(6L, o.Periods[1].CumulativeOutsideMinutes);
            Assert.IsFalse(o.Periods[1].ExceededHere);
            Assert.AreEqual(Exposure.Zone.Within, o.Periods[2].Zone);
            Assert.AreEqual(6L, o.Periods[2].CumulativeOutsideMinutes);
            Assert.AreEqual(Exposure.Zone.Below, o.Periods[3].Zone);
            Assert.AreEqual(12L, o.Periods[3].CumulativeOutsideMinutes);
            Assert.IsTrue(o.Periods[3].ExceededHere);
            Assert.AreEqual(Exposure.Zone.Within, o.Periods[4].Zone);
            Assert.AreEqual(12L, o.Periods[4].CumulativeOutsideMinutes);
            Assert.AreEqual(Exposure.Zone.Above, o.Periods[5].Zone);
            Assert.AreEqual(15L, o.Periods[5].CumulativeOutsideMinutes);
            Assert.IsFalse(o.Periods[5].ExceededHere);
        }

        [Test]
        public void ReturnToNormDoesNotResetPriorUsage()
        {
            var exact = new[]
            {
                new Period("p1", 0, 6, 70),
                new Period("p2", 6, 30, 40),
                new Period("p3", 30, 34, 10)
            };

            var atLimit = Exposure.Evaluate(Required, 20, 60, 10, exact);
            Assert.AreEqual(Exposure.Outcome.WithinLimit, atLimit.Status);
            Assert.IsNotNull(atLimit.Output);
            Assert.AreEqual(10L, atLimit.Output.TotalOutsideMinutes);
            Assert.AreEqual(0L, atLimit.Output.ExcessOverLimitMinutes);
            Assert.IsNull(atLimit.Output.FirstExceededMinute);
            Assert.IsNull(atLimit.Output.FirstExceededPeriodId);
            Assert.AreEqual(6L, atLimit.Output.Periods[1].CumulativeOutsideMinutes);

            var over = new[]
            {
                new Period("p1", 0, 6, 70),
                new Period("p2", 6, 30, 40),
                new Period("p3", 30, 35, 10)
            };

            var exceeded = Exposure.Evaluate(Required, 20, 60, 10, over);
            Assert.AreEqual(Exposure.Outcome.LimitExceeded, exceeded.Status);
            Assert.IsNotNull(exceeded.Output);
            Assert.AreEqual(11L, exceeded.Output.TotalOutsideMinutes);
            Assert.AreEqual(1L, exceeded.Output.ExcessOverLimitMinutes);
            Assert.AreEqual(35L, exceeded.Output.FirstExceededMinute);
            Assert.AreEqual("p3", exceeded.Output.FirstExceededPeriodId);
            Assert.IsTrue(exceeded.Output.Periods[2].ExceededHere);
        }

        [Test]
        public void ClosedPointNormAndZeroLimitWorkAtBoundaries()
        {
            var within = new[] { new Period("ok", 10, 20, 20) };
            var okRes = Exposure.Evaluate(Required, 20, 20, 0, within);
            Assert.AreEqual(Exposure.Outcome.WithinLimit, okRes.Status);
            Assert.AreEqual(0L, okRes.Output.TotalOutsideMinutes);
            Assert.IsNull(okRes.Output.FirstExceededMinute);

            var outside = new[]
            {
                new Period("ok", 10, 20, 20),
                new Period("bad", 20, 23, 21)
            };
            var badRes = Exposure.Evaluate(Required, 20, 20, 0, outside);
            Assert.AreEqual(Exposure.Outcome.LimitExceeded, badRes.Status);
            Assert.AreEqual(3L, badRes.Output.TotalOutsideMinutes);
            Assert.AreEqual(3L, badRes.Output.ExcessOverLimitMinutes);
            Assert.AreEqual(21L, badRes.Output.FirstExceededMinute);
            Assert.AreEqual("bad", badRes.Output.FirstExceededPeriodId);
        }

        [Test]
        public void HandlesLargeSimulationTimestampsWithoutOverflow()
        {
            long start = long.MaxValue - 5;
            var periods = new[] { new Period("hi", start, long.MaxValue, 80) };

            var within = Exposure.Evaluate(Required, 20, 60, 5, periods);
            Assert.AreEqual(Exposure.Outcome.WithinLimit, within.Status);
            Assert.AreEqual(5L, within.Output.TotalOutsideMinutes);
            Assert.IsNull(within.Output.FirstExceededMinute);

            var exceeded = Exposure.Evaluate(Required, 20, 60, 2, periods);
            Assert.AreEqual(Exposure.Outcome.LimitExceeded, exceeded.Status);
            Assert.AreEqual(long.MaxValue - 2, exceeded.Output.FirstExceededMinute);
            Assert.AreEqual(3L, exceeded.Output.ExcessOverLimitMinutes);
        }

        [Test]
        public void CargoFitVerdictsReturnNoResult()
        {
            var sample = new[] { new Period("p1", 0, 5, 40) };

            var unknownNull = Exposure.Evaluate(null, 20, 60, 5, sample);
            Assert.AreEqual(Exposure.Outcome.Unknown, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.Missing.Count);
            Assert.IsNull(unknownNull.Output);

            var unknownBit = Exposure.Evaluate((CargoFit.Feature)8, 20, 60, 5, sample);
            Assert.AreEqual(Exposure.Outcome.Unknown, unknownBit.Status);
            Assert.AreEqual(0, unknownBit.Missing.Count);
            Assert.IsNull(unknownBit.Output);

            var none = Exposure.Evaluate(CargoFit.Feature.None, 20, 60, 5, sample);
            Assert.AreEqual(Exposure.Outcome.Incompatible, none.Status);
            Assert.AreEqual(new[] { CargoFit.Feature.Pallets, CargoFit.Feature.Refrigeration }, none.Missing.ToArray());
            Assert.IsNull(none.Output);

            var onlyPallets = Exposure.Evaluate(CargoFit.Feature.Pallets, 20, 60, 5, sample);
            Assert.AreEqual(Exposure.Outcome.Incompatible, onlyPallets.Status);
            Assert.AreEqual(new[] { CargoFit.Feature.Refrigeration }, onlyPallets.Missing.ToArray());
            Assert.IsNull(onlyPallets.Output);

            var onlyRefrig = Exposure.Evaluate(CargoFit.Feature.Refrigeration, 20, 60, 5, sample);
            Assert.AreEqual(Exposure.Outcome.Incompatible, onlyRefrig.Status);
            Assert.AreEqual(new[] { CargoFit.Feature.Pallets }, onlyRefrig.Missing.ToArray());
            Assert.IsNull(onlyRefrig.Output);

            var ok = Exposure.Evaluate(Required, 20, 60, 5, sample);
            Assert.AreEqual(Exposure.Outcome.WithinLimit, ok.Status);
            Assert.AreEqual(0, ok.Missing.Count);
            Assert.IsNotNull(ok.Output);
        }

        [Test]
        public void RejectsInvalidDataAndAllowsOrdinalDistinctIds()
        {
            var valid = new[] { new Period("p1", 0, 5, 40) };

            Assert.Throws<ArgumentOutOfRangeException>(() => Exposure.Evaluate(Required, -2732, 60, 5, valid));
            Assert.Throws<ArgumentOutOfRangeException>(() => Exposure.Evaluate(Required, 20, -2732, 5, valid));
            Assert.Throws<ArgumentException>(() => Exposure.Evaluate(Required, 70, 60, 5, valid));
            Assert.Throws<ArgumentOutOfRangeException>(() => Exposure.Evaluate(Required, 20, 60, -1, valid));
            Assert.Throws<ArgumentNullException>(() => Exposure.Evaluate(Required, 20, 60, 5, null));
            Assert.Throws<ArgumentException>(() => Exposure.Evaluate(Required, 20, 60, 5, Array.Empty<Period>()));

            Assert.Throws<ArgumentException>(() => Exposure.Evaluate(Required, 20, 60, 5,
                new[] { new Period(" ", 0, 5, 40) }));
            Assert.Throws<ArgumentException>(() => Exposure.Evaluate(Required, 20, 60, 5,
                new[] { new Period(" p1", 0, 5, 40) }));
            Assert.Throws<ArgumentException>(() => Exposure.Evaluate(Required, 20, 60, 5,
                new[] { new Period("p1", 0, 5, 40), new Period("p1", 5, 8, 40) }));
            Assert.Throws<ArgumentException>(() => Exposure.Evaluate(Required, 20, 60, 5,
                new[] { new Period("p1", -1, 5, 40) }));
            Assert.Throws<ArgumentException>(() => Exposure.Evaluate(Required, 20, 60, 5,
                new[] { new Period("p1", 5, 5, 40) }));
            Assert.Throws<ArgumentException>(() => Exposure.Evaluate(Required, 20, 60, 5,
                new[] { new Period("p1", 6, 5, 40) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Exposure.Evaluate(Required, 20, 60, 5,
                new[] { new Period("p1", 0, 5, -2732) }));
            Assert.Throws<ArgumentException>(() => Exposure.Evaluate(Required, 20, 60, 5,
                new[] { new Period("p1", 0, 5, 40), new Period("p2", 4, 8, 40) }));
            Assert.Throws<ArgumentException>(() => Exposure.Evaluate(Required, 20, 60, 5,
                new[] { new Period("p1", 0, 5, 40), new Period("p2", 6, 8, 40) }));

            var ordinalDistinct = Exposure.Evaluate(Required, 20, 60, 5,
                new[] { new Period("p1", 0, 3, 40), new Period("P1", 3, 6, 40) });
            Assert.AreEqual(Exposure.Outcome.WithinLimit, ordinalDistinct.Status);
            Assert.AreEqual(new[] { "p1", "P1" }, ordinalDistinct.Output.Periods.Select(p => p.Id).ToArray());
        }

        [Test]
        public void RepeatabilityDoesNotMutateInput()
        {
            var periods = new[]
            {
                new Period("a", 480, 486, 75),
                new Period("b", 486, 496, 35),
                new Period("c", 496, 502, 10)
            };
            var snapshot = (Period[])periods.Clone();

            var first = Exposure.Evaluate(Required, 20, 60, 8, periods);
            var second = Exposure.Evaluate(Required, 20, 60, 8, periods);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.TotalDurationMinutes, second.Output.TotalDurationMinutes);
            Assert.AreEqual(first.Output.TotalWithinMinutes, second.Output.TotalWithinMinutes);
            Assert.AreEqual(first.Output.TotalOutsideMinutes, second.Output.TotalOutsideMinutes);
            Assert.AreEqual(first.Output.MinutesBelowNorm, second.Output.MinutesBelowNorm);
            Assert.AreEqual(first.Output.MinutesAboveNorm, second.Output.MinutesAboveNorm);
            Assert.AreEqual(first.Output.OutsidePeriodCount, second.Output.OutsidePeriodCount);
            Assert.AreEqual(first.Output.ExcessOverLimitMinutes, second.Output.ExcessOverLimitMinutes);
            Assert.AreEqual(first.Output.FirstExceededMinute, second.Output.FirstExceededMinute);
            Assert.AreEqual(first.Output.FirstExceededPeriodId, second.Output.FirstExceededPeriodId);
            Assert.IsTrue(first.Output.Periods.SequenceEqual(second.Output.Periods));
            Assert.AreEqual(snapshot, periods);
        }
    }
}
