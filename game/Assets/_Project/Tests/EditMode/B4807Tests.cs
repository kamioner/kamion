using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CandleGate;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times are synthetic simulation minutes.
    public class B4807Tests
    {
        private static readonly Period[] Empty = new Period[0];
        private static readonly Period[] Open = { new Period("d", 0, 60) };

        [Test]
        public void DepartureAtClosureStartAndTouchingWindows()
        {
            var windows = new[] { new Period("a", 15, 50), new Period("A", 0, 15) };
            var result = Plan(Feature.Pallets, 10, 2, 6, 2, windows,
                new[] { new Period("b", 20, 40) });
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            var visit = result.Visit.Value;
            Assert.AreEqual(10L, visit.Entry);
            Assert.AreEqual(12L, visit.UnloadStart);
            Assert.AreEqual(18L, visit.ExitStart);
            Assert.AreEqual(20L, visit.Departure);
            Assert.AreEqual("a", windows[0].Id);
        }

        [Test]
        public void OverlappingNestedAndTouchingBans()
        {
            var bans = new[] { new Period("b", 15, 30), new Period("a", 9, 20),
                new Period("c", 16, 17), new Period("e", 30, 35) };
            var result = Plan(Feature.Pallets | Feature.Refrigeration, 0, 2, 6, 2, Open, bans);
            Assert.AreEqual(35L, result.Visit.Value.Entry);
            Assert.AreEqual(45L, result.Visit.Value.Departure);
            Assert.AreEqual("b", bans[0].Id);
        }

        [Test]
        public void BanSpansGapAndArrivalIsInsideBan()
        {
            var windows = new[] { new Period("x", 0, 20), new Period("y", 25, 45) };
            var result = Plan(Feature.Pallets, 8, 2, 6, 2, windows,
                new[] { new Period("b", 5, 35) });
            Assert.AreEqual(35L, result.Visit.Value.Entry);
            Assert.AreEqual(45L, result.Visit.Value.Departure);
        }

        [Test]
        public void NoSplittingAcrossClosure()
        {
            var result = Plan(Feature.Pallets, 1, 2, 6, 2, Open,
                new[] { new Period("b", 10, 51) });
            Assert.AreEqual(Outcome.NoSlot, result.Status);
            Assert.AreEqual(null, result.Visit);
            Assert.AreEqual(Outcome.NoSlot, Plan(Feature.Pallets, 0, 1, 1, 1, Empty, Empty).Status);
        }

        [Test]
        public void ContinuousAcrossMidnight()
        {
            var windows = new[] { new Period("x", 1435, 1441), new Period("y", 1439, 1445) };
            var result = Plan(Feature.Pallets, 0, 2, 6, 2, windows, Empty);
            Assert.AreEqual(1435L, result.Visit.Value.Entry);
            Assert.AreEqual(1445L, result.Visit.Value.Departure);
        }

        [Test]
        public void UnknownSkipsSchedule()
        {
            var result = Plan(null, 0, 1, 1, 1, null, null);
            Assert.AreEqual(Verdict.Unknown, result.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, result.Status);
            Assert.AreEqual(null, result.Visit);
        }

        [Test]
        public void IncompatibleSkipsSchedule()
        {
            var result = Plan(Feature.None, 0, 1, 1, 1, Open, Empty);
            Assert.AreEqual(Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, result.Status);
            Assert.AreEqual(null, result.Visit);
        }

        [Test]
        public void InvalidDefinitionsEvenAfterValidSlot()
        {
            foreach (var bad in new[] { default(Period), new Period(" ", 1, 2),
                new Period("d", 70, 80), new Period("b", -1, 2),
                new Period("b", 70, 70), new Period("b", 90, 80) })
            {
                var result = Plan(Feature.Pallets, 0, 1, 1, 1, Open, new[] { bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(null, result.Visit);
            }
            Assert.AreEqual(Outcome.InvalidData, Plan(Feature.Pallets, 0, 1, 1, 1, null, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Feature.Pallets, 0, 1, 1, 1, Open, null).Status);
        }

        [Test]
        public void InvalidTimesAndOverflow()
        {
            Assert.AreEqual(Outcome.InvalidData, Plan(Feature.Pallets, -1, 1, 1, 1, Open, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Feature.Pallets, 0, 0, 1, 1, Open, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Feature.Pallets, 0, 1, -1, 1, Open, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Feature.Pallets, 0, 1, 1, 0, Open, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Feature.Pallets, 0, long.MaxValue, 1, 1, Open, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Feature.Pallets, long.MaxValue, 1, 1, 1, Open, Empty).Status);
        }

        [Test]
        public void LastRepresentableDeparture()
        {
            var windows = new[] { new Period("x", long.MaxValue - 3, long.MaxValue) };
            Assert.AreEqual(long.MaxValue, Plan(Feature.Pallets, 0, 1, 1, 1, windows, Empty).Visit.Value.Departure);
            Assert.AreEqual(Outcome.NoSlot, Plan(Feature.Pallets, 0, 1, 2, 1, windows, Empty).Status);
        }
    }
}
