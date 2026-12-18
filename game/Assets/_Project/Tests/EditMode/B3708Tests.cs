using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LinenDockSlot;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic schedules in simulation minutes.
    public class B3708Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Dock Ramp(string id, params Interval[] busy) =>
            new Dock(id, new Interval(10, 60), busy);

        [Test]
        public void OverlapsAndRepeatedEventsLeaveExactlyEnoughTime()
        {
            var busy = new[] { new Interval(25, 45), new Interval(10, 30),
                new Interval(12, 14), new Interval(10, 30) };
            var original = (Interval[])busy.Clone();
            var result = Find(Pallets, 11, 15, new[] { Ramp("A", busy) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual(45L, result.Slot.Value.Start);
            Assert.AreEqual(60L, result.Slot.Value.End);
            Assert.AreEqual(original, busy);
        }

        [Test]
        public void WaitUntilOpeningAndFinishAtReservationStart()
        {
            var dock = Ramp("A", new Interval(0, 10), new Interval(20, 70));
            var result = Find(Pallets, 0, 10, new[] { dock });
            Assert.AreEqual(10L, result.Slot.Value.Start);
            Assert.AreEqual(20L, result.Slot.Value.End);
        }

        [Test]
        public void EarlierStartWinsThenOrdinalId()
        {
            var docks = new[] { Ramp("A", new Interval(12, 40)), Ramp("a"), Ramp("Z") };
            var result = Find(Pallets | CargoFit.Feature.Refrigeration, 19, 5, docks);
            Assert.AreEqual("Z", result.DockId);
            Assert.AreEqual(19L, result.Slot.Value.Start);
            Assert.AreEqual("A", docks[0].Id);
        }

        [Test]
        public void SeparateGapsCannotBeCombined()
        {
            var result = Find(Pallets, 10, 21, new[] { Ramp("A", new Interval(30, 40)) });
            Assert.AreEqual(Outcome.NoSlot, result.Status);
            Assert.IsNull(result.Slot);
            Assert.IsNull(result.DockId);
        }

        [Test]
        public void ClosedOrNoDocks()
        {
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 60, 1, new[] { Ramp("A") }).Status);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 1, new Dock[0]).Status);
        }

        [Test]
        public void NoWrapAtMaximumMinute()
        {
            const long end = long.MaxValue;
            var docks = new[] { new Dock("A", new Interval(0, end), new Interval[0]) };
            Assert.AreEqual(end, Find(Pallets, end - 1, 1, docks).Slot.Value.End);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, end - 1, 2, docks).Status);
        }

        [Test]
        public void UnknownSkipsSchedule()
        {
            var result = Find(null, -1, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, result.Status);
            Assert.IsNull(result.Slot);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Find((CargoFit.Feature)8, 0, 1, null).Fit);
        }

        [Test]
        public void IncompatibleSkipsSchedule()
        {
            var result = Find(CargoFit.Feature.None, -1, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, result.Status);
            Assert.IsNull(result.Slot);
        }

        [Test]
        public void RejectInvalidRequest()
        {
            var docks = new[] { Ramp("A") };
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, -1, 1, docks).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 0, docks).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, -1, docks).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, null).Status);
        }

        [Test]
        public void ValidateEvenAfterFindingASlot()
        {
            foreach (var bad in new[] { Ramp(null), Ramp(""), Ramp(" "), Ramp("A"),
                new Dock("B", new Interval(0, 1), null),
                new Dock("B", new Interval(2, 1), new Interval[0]),
                new Dock("B", new Interval(-1, 1), new Interval[0]),
                Ramp("B", new Interval(5, 5)), Ramp("B", new Interval(-1, 2)),
                Ramp("B", new Interval(30, 20)) })
            {
                var result = Find(Pallets, 10, 1, new[] { Ramp("A"), bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Slot);
            }
        }
    }
}
