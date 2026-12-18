using System;
using Game.Gameplay;
using NUnit.Framework;
using I = Game.Gameplay.RinkYard.Interval;
using S = Game.Gameplay.RinkYard.Status;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all example schedules and phase lengths.
    public class B5009Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly I[] Empty = Array.Empty<I>();

        private static void Reject(S expected, (S Status, RinkYard.Plan? Visit) result)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Visit.HasValue);
        }

        [Test]
        public void OverlapsAndNestedClassesLeaveEarliestContinuousStay()
        {
            var windows = new[] { new I("later", 100, 150), new I("early", 0, 60) };
            var blocks = new[] { new I("b", 15, 30), new I("a", 9, 20), new I("c", 16, 18) };
            var result = RinkYard.Schedule(Pallets, 0, 2, 5, 3, windows, blocks);
            Assert.AreEqual(S.Planned, result.Status);
            var plan = result.Visit.Value;
            Assert.AreEqual(30, plan.EntryStart);
            Assert.AreEqual(32, plan.UnloadStart);
            Assert.AreEqual(37, plan.ExitStart);
            Assert.AreEqual(40, plan.Departure);
            Assert.AreEqual(result, RinkYard.Schedule(Pallets, 0, 2, 5, 3, windows, blocks));
            Assert.AreEqual("later", windows[0].Id);
            Assert.AreEqual("b", blocks[0].Id);
        }

        [TestCase(10, S.Planned)]
        [TestCase(11, S.NoSlot)]
        public void FinishAtClassStartOrMissByOneMinute(int arrival, S expected)
        {
            var result = RinkYard.Schedule(Pallets, arrival, 2, 5, 3,
                new[] { new I("yard", 0, 35) },
                new[] { new I("first", 0, 10), new I("second", 20, 26) });
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(expected == S.Planned ? (long?)20 : null, result.Visit?.Departure);
        }

        [Test]
        public void ClassCrossesClosedPeriodAndOpeningsJoinAcrossMidnight()
        {
            var result = RinkYard.Schedule(Pallets, 1400, 2, 5, 3,
                new[] { new I("a", 1400, 1410), new I("b", 1430, 1440),
                    new I("c", 1440, 1444), new I("d", 1442, 1446) },
                new[] { new I("lesson", 1390, 1436) });
            Assert.AreEqual(1436, result.Visit?.EntryStart);
            Assert.AreEqual(1446, result.Visit?.Departure);
        }

        [Test]
        public void CannotCombineSeparatedGapsOrUseClosedYard()
        {
            Reject(S.NoSlot, RinkYard.Schedule(Pallets, 0, 2, 5, 3, Empty, Empty));
            Reject(S.NoSlot, RinkYard.Schedule(Pallets, 0, 2, 5, 3,
                new[] { new I("a", 0, 9), new I("b", 10, 19) }, Empty));
        }

        [Test]
        public void CargoVerdictPrecedesCalendarValidation()
        {
            Reject(S.Unknown, RinkYard.Schedule(null, 0, 1, 1, 1, null, null));
            Reject(S.Unknown, RinkYard.Schedule((CargoFit.Feature)99, 0, 1, 1, 1, null, null));
            Reject(S.Incompatible, RinkYard.Schedule(CargoFit.Feature.None, 0, 1, 1, 1, null, null));
            Assert.AreEqual(S.Planned, RinkYard.Schedule(Pallets | CargoFit.Feature.Refrigeration,
                0, 1, 1, 1, new[] { new I("a", 0, 3) }, Empty).Status);
        }

        [Test]
        public void RejectMalformedCalendarsEvenAfterFeasibleOpening()
        {
            var good = new[] { new I("a", 0, 50) };
            foreach (var bad in new I[][] { null, new[] { default(I) }, new[] { new I(" ", 1, 2) },
                new[] { new I("b", -1, 1) }, new[] { new I("b", 2, 2) },
                new[] { new I("b", 3, 2) }, new[] { good[0], new I("a", 60, 70) } })
            {
                Reject(S.InvalidData, RinkYard.Schedule(Pallets, 0, 1, 1, 1, bad, Empty));
                Reject(S.InvalidData, RinkYard.Schedule(Pallets, 0, 1, 1, 1, good, bad));
            }
        }

        [TestCase(-1L, 1L, 1L, 1L)]
        [TestCase(0L, 0L, 1L, 1L)]
        [TestCase(0L, 1L, -1L, 1L)]
        [TestCase(0L, 1L, 1L, 0L)]
        [TestCase(0L, long.MaxValue, 1L, 1L)]
        [TestCase(long.MaxValue - 2, 1L, 1L, 1L)]
        public void InvalidTimes(long arrival, long entry, long unload, long exit)
        {
            Reject(S.InvalidData, RinkYard.Schedule(Pallets, arrival, entry, unload, exit, Empty, Empty));
        }

        [Test]
        public void LastRepresentableDeparture()
        {
            var result = RinkYard.Schedule(Pallets, long.MaxValue - 3, 1, 1, 1,
                new[] { new I("a", 0, long.MaxValue) }, Empty);
            Assert.AreEqual(long.MaxValue, result.Visit?.Departure);
        }
    }
}
