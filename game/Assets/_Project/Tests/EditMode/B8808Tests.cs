using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ReliefMapVisit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional school timetable and operation durations.
    public class B8808Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void EarliestContinuousSlotIsRepeatableAndLeavesInputsIntact()
        {
            var presence = new[] { new Window(60, 80), new Window(10, 50) };
            var breaks = new[] { new Window(65, 80), new Window(12, 19), new Window(30, 45) };
            var result = Plan(Pallets, 15, 5, 3, presence, breaks);
            Assert.AreEqual((CargoFit.Verdict.Compatible, Outcome.Scheduled, (long?)30, (long?)15), result);
            Assert.AreEqual(result, Plan(Pallets, 15, 5, 3, presence, breaks));
            Assert.AreEqual(60L, presence[0].From);
            Assert.AreEqual(65L, breaks[0].From);
        }

        [Test]
        public void TouchingWindowsAllowFinishAtBellAcrossMidnight()
        {
            var presence = new[] { new Window(1440, 1446), new Window(1430, 1440) };
            var breaks = new[] { new Window(1432, 1442), new Window(1434, 1435), new Window(1442, 1445) };
            var result = Plan(Pallets, 1437, 5, 3, presence, breaks);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual(1437L, result.Start);
            Assert.AreEqual(0L, result.Wait);
            Assert.AreEqual(Outcome.NoSlot, Plan(Pallets, 1438, 5, 3, presence, breaks).Status);
        }

        [Test]
        public void CannotBridgeGapOrUseEmptyCalendar()
        {
            var presence = new[] { new Window(0, 10) };
            var breaks = new[] { new Window(0, 4), new Window(5, 10) };
            Assert.AreEqual((CargoFit.Verdict.Compatible, Outcome.NoSlot, (long?)null, (long?)null),
                Plan(Pallets, 0, 4, 4, presence, breaks));
            Assert.AreEqual(Outcome.NoSlot, Plan(Pallets, 0, 1, 1, new Window[0], breaks).Status);
        }

        [Test]
        public void ValidatesAllDataEvenAfterAFeasibleSlot()
        {
            var w = new[] { new Window(0, 20) };
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, -1, 1, 1, w, w).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 0, 0, 1, w, w).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 0, 1, -1, w, w).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 0, 1, 1, null, w).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 0, 1, 1, w, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 0, 1, 1, w,
                new[] { w[0], new Window(30, 30) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 0, 1, 1, new[] { new Window(-1, 3) }, w).Status);
        }

        [Test]
        public void GuardsDurationAndTimelineLimits()
        {
            const long max = long.MaxValue;
            var w = new[] { new Window(max - 2, max) };
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 0, max, 1, w, w).Status);
            Assert.AreEqual(Outcome.NoSlot, Plan(Pallets, max - 1, 1, 1, w, w).Status);
            Assert.AreEqual(max - 2, Plan(Pallets, 0, 1, 1, w, w).Wait);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual((CargoFit.Verdict.Unknown, Outcome.Skipped, (long?)null, (long?)null),
                Plan(null, -1, 0, 0, null, null));
            Assert.AreEqual((CargoFit.Verdict.Incompatible, Outcome.Skipped, (long?)null, (long?)null),
                Plan(CargoFit.Feature.None, -1, 0, 0, null, null));
        }
    }
}
