using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FossilTourEscort;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all example schedules and durations are synthetic.
    public class B6107Tests
    {
        private static Shift[] Duty => new[] { new Shift("X", 0, 100) };

        [Test]
        public void EarliestContinuousPairAcrossMidnight()
        {
            var drivers = new[] { new Shift("A", 1500, 1600), new Shift("B", 1420, 1450) };
            var curators = new[] { new Shift("C", 1420, 1431), new Shift("D", 1435, 1450) };
            var result = Find(Pallets | Refrigeration, 1430, 15, drivers, curators);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            var slot = result.Booking.Value;
            Assert.AreEqual("B", slot.DriverId);
            Assert.AreEqual("D", slot.CuratorId);
            Assert.AreEqual(1435, slot.StartMinute);
            Assert.AreEqual(1450, slot.EndMinute);
            Assert.AreEqual(5, slot.WaitMinutes);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void HandoverAllowsExactEndButNeverJoinsPeople(bool driverChanges)
        {
            var split = new[] { new Shift("A", 0, 10), new Shift("B", 10, 15) };
            var drivers = driverChanges ? split : Duty;
            var curators = driverChanges ? Duty : split;
            var exact = Find(Pallets, 4, 6, drivers, curators).Booking.Value;
            Assert.AreEqual(0, exact.WaitMinutes);
            Assert.AreEqual(10, exact.EndMinute);
            var longer = Find(Pallets, 4, 7, drivers, curators);
            Assert.AreEqual(Outcome.NoSlot, longer.Status);
            Assert.IsNull(longer.Booking);
            var next = Find(Pallets, 10, 5, drivers, curators).Booking.Value;
            Assert.AreEqual("B", driverChanges ? next.DriverId : next.CuratorId);
        }

        [Test]
        public void SeparateShiftsOfOnePersonStaySeparate()
        {
            var shifts = new[] { new Shift("A", 0, 5), new Shift("A", 5, 10) };
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 6, shifts, Duty).Status);
            Assert.AreEqual(5, Find(Pallets, 3, 5, shifts, Duty).Booking.Value.StartMinute);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutReordering()
        {
            var drivers = new[] { new Shift("a", 0, 20), new Shift("Z", 5, 15) };
            var curators = new[] { new Shift("b", 0, 20), new Shift("Y", 3, 14) };
            var first = Find(Pallets, 6, 8, drivers, curators);
            Assert.AreEqual("Z", first.Booking.Value.DriverId);
            Assert.AreEqual("Y", first.Booking.Value.CuratorId);
            Assert.AreEqual(first, Find(Pallets, 6, 8, drivers, curators));
            Assert.AreEqual("a", drivers[0].PersonId);
            Assert.AreEqual("b", curators[0].PersonId);
        }

        [Test]
        public void EmptyAndTouchingSchedulesAreInfeasible()
        {
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 1, Duty, new Shift[0]).Status);
            var late = new[] { new Shift("L", 100, 110) };
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 1, Duty, late).Status);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void CargoBlocksOperation(int? flags, CargoFit.Verdict expected)
        {
            var result = Find((CargoFit.Feature?)flags, 0, 1, Duty, Duty);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Booking);
        }

        [TestCase(null, 0, 10)]
        [TestCase(" ", 0, 10)]
        [TestCase("X", 0, 100)]
        [TestCase("Y", -1, 10)]
        [TestCase("Y", 5, 5)]
        [TestCase("Y", 5, 4)]
        public void InvalidEvenAfterUsableShift(string id, int from, int to)
        {
            var shifts = new[] { Duty[0], new Shift(id, from, to) };
            var result = Find(Pallets, 0, 1, Duty, shifts);
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.IsNull(result.Booking);
        }

        [TestCase(-1L, 1L)]
        [TestCase(0L, 0L)]
        [TestCase(0L, -1L)]
        [TestCase(long.MaxValue, 1L)]
        public void InvalidTime(long arrival, long duration)
        {
            var result = Find(Pallets, arrival, duration, Duty, Duty);
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.IsNull(result.Booking);
        }

        [Test]
        public void MissingScheduleIsInvalid()
        {
            Assert.AreEqual(Outcome.InvalidInput, Find(Pallets, 0, 1, null, Duty).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Pallets, 0, 1, Duty, null).Status);
        }

        [Test]
        public void LastRepresentableMinuteDoesNotWrap()
        {
            var last = new[] { new Shift("Z", long.MaxValue - 1, long.MaxValue) };
            var slot = Find(Pallets, 0, 1, last, last).Booking.Value;
            Assert.AreEqual(long.MaxValue, slot.EndMinute);
            Assert.AreEqual(long.MaxValue - 1, slot.WaitMinutes);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 2, last, last).Status);
        }
    }
}
