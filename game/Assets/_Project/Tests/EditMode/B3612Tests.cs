using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CableReelRepairQueue;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: simulation minutes for all scenarios.
    public class B3612Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UrgentArrivalWaitsAndFinishBoundaryParticipates()
        {
            var jobs = new[]
            {
                new Repair("later", 20, 2, 22),
                new Repair("urgent", 3, 2, 8),
                new Repair("first", 1, 5, 15),
                new Repair("boundary", 6, 1, 6),
                new Repair("waiting", 1, 1, 16)
            };
            var original = (Repair[])jobs.Clone();
            var result = Schedule(Pallets, jobs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual(5, result.Slots.Count);
            CheckSlot(result.Slots[0], "first", 1, 6, 0);
            CheckSlot(result.Slots[1], "boundary", 6, 7, 1);
            CheckSlot(result.Slots[2], "urgent", 7, 9, 1);
            CheckSlot(result.Slots[3], "waiting", 9, 10, 0);
            CheckSlot(result.Slots[4], "later", 20, 22, 0);
            for (int i = 0; i < jobs.Length; i++)
                Assert.AreEqual(original[i], jobs[i]);
        }

        private static void CheckSlot(Slot slot, string id, long start, long end, long late)
        {
            Assert.AreEqual(id, slot.Id);
            Assert.AreEqual(start, slot.StartMinute);
            Assert.AreEqual(end, slot.EndMinute);
            Assert.AreEqual(late, slot.LateMinutes);
        }

        [Test]
        public void EqualDeadlinesUseOrdinalIdEvenWhenOverdue()
        {
            var result = Schedule(Pallets, new[] { new Repair("a", 4, 1, 2), new Repair("Z", 4, 2, 2) });
            CheckSlot(result.Slots[0], "Z", 4, 6, 4);
            CheckSlot(result.Slots[1], "a", 6, 7, 5);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Schedule(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, unknown.Status);
            Assert.AreEqual(0, unknown.Slots.Count);
            var rejected = Schedule(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, rejected.Status);
            Assert.AreEqual(0, rejected.Slots.Count);
        }

        [Test]
        public void EmptyQueueHasNoJobToSchedule()
        {
            var result = Schedule(Pallets, new Repair[0]);
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.AreEqual(0, result.Slots.Count);
        }

        [Test]
        public void RejectsInvalidObjectsAndRanges()
        {
            Invalid(null);
            Invalid(new Repair(null, 0, 1, 1));
            Invalid(new Repair("", 0, 1, 1));
            Invalid(new Repair(" ", 0, 1, 1));
            Invalid(new Repair("x", 0, 1, 1), new Repair("x", 1, 1, 2));
            Invalid(new Repair("x", -1, 1, 1));
            Invalid(new Repair("x", 0, 0, 1));
            Invalid(new Repair("x", 0, -1, 1));
            Invalid(new Repair("x", 0, 1, -1));
        }

        private static void Invalid(params Repair[] jobs)
        {
            var result = Schedule(Pallets, jobs);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.Slots.Count);
        }

        [Test]
        public void OverflowDiscardsPartialSchedule()
        {
            var first = new Repair("A", long.MaxValue - 1, 1, 0);
            CheckSlot(Schedule(Pallets, new[] { first }).Slots[0], "A", long.MaxValue - 1, long.MaxValue, long.MaxValue);
            Invalid(first, new Repair("B", long.MaxValue - 1, 1, long.MaxValue));
        }
    }
}
