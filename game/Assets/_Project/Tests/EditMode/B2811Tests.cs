using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.NurseryCrew;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B2811Tests
    {
        // WORKING_VALUE: all sample schedules and durations.
        [Test]
        public void EarliestContinuousSlotWinsWithOrdinalTieBreak()
        {
            var shifts = new[] {
                new Shift("A", 15, 40), new Shift("a", 10, 30),
                new Shift("Z", 20, 35), new Shift("Z", 5, 20), new Shift("Z", 7, 9)
            };
            var result = Find(Pallets, 10, 30, 20, shifts);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual("Z", result.Slot.Value.CrewId);
            Assert.AreEqual(10L, result.Slot.Value.Start);
            Assert.AreEqual(30L, result.Slot.Value.End);
            Assert.AreEqual("A", shifts[0].CrewId);
        }

        [Test]
        public void DifferentCrewsCannotShareUnloading()
        {
            var result = Find(Pallets, 10, 30, 20,
                new[] { new Shift("A", 10, 20), new Shift("B", 20, 30) });
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.IsNull(result.Slot);
        }

        [Test]
        public void GapAndEmptyRosterGiveNoSolution()
        {
            Assert.AreEqual(Outcome.NoSolution, Find(Pallets, 10, 31, 20,
                new[] { new Shift("A", 10, 20), new Shift("A", 21, 31) }).Status);
            Assert.AreEqual(Outcome.NoSolution, Find(Pallets, 10, 30, 1, new Shift[0]).Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Find(null, 0, 0, 0, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Find(None, 0, 0, 0, null).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Pallets, 0, 0, 0, null).Status);
        }

        [Test]
        public void InvalidEvenAfterUsableShift()
        {
            var shifts = new[] { new Shift("A", 0, 10), new Shift("B", 5, 5) };
            Assert.AreEqual(Outcome.InvalidInput, Find(Pallets, 0, 10, 5, shifts).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Pallets, 0, 10, 0, new Shift[0]).Status);
        }

        [Test]
        public void CheckRemainingMinutesBeforeAddition()
        {
            const long end = long.MaxValue;
            var shifts = new[] { new Shift("A", end - 2, end) };
            Assert.AreEqual(Outcome.NoSolution, Find(Pallets, 0, end, 3, shifts).Status);
            Assert.AreEqual(end, Find(Pallets, 0, end, 2, shifts).Slot.Value.End);
            Assert.AreEqual(end - 1, Find(Pallets, 0, end, 1, shifts).Slot.Value.End);
        }
    }
}
