using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StageTourRepair;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs and minutes are synthetic.
    public class B3215Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ShortestFirstIncludesDepartureAndPreservesInput()
        {
            var jobs = new[] { ("X", 9L), ("a", 4L), ("Z", 4L), ("B", 2L) };
            var original = ((string, long)[])jobs.Clone();
            var result = Plan(Pallets, 100, 106, jobs);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(2, result.Schedule.Count);
            Assert.AreEqual(("B", 100L, 102L), result.Schedule[0]);
            Assert.AreEqual(("Z", 102L, 106L), result.Schedule[1]);
            Assert.AreEqual(2, result.DeferredIds.Count);
            Assert.AreEqual("a", result.DeferredIds[0]);
            Assert.AreEqual("X", result.DeferredIds[1]);
            for (int i = 0; i < jobs.Length; i++)
                Assert.AreEqual(original[i], jobs[i]);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Plan(null, 2, 1, null);
            var incompatible = Plan(CargoFit.Feature.None, 2, 1, null);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.AreEqual(Outcome.Incompatible, incompatible.Status);
            Assert.AreEqual(0, unknown.Schedule.Count + unknown.DeferredIds.Count);
            Assert.AreEqual(0, incompatible.Schedule.Count + incompatible.DeferredIds.Count);
        }

        [Test]
        public void RejectsInvalidInputBeforeScheduling()
        {
            var jobs = new[] { ("A", 1L) };
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 1, 0, jobs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, -1, 1, jobs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 0, 1, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 0, 1, new[] { (" ", 1L) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 0, 1, new[] { ("A", -1L) }).Status);
            var duplicate = Plan(Pallets, 0, 1, new[] { ("A", 1L), ("A", 2L) });
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.AreEqual(0, duplicate.Schedule.Count + duplicate.DeferredIds.Count);
        }

        [Test]
        public void TooLongEvenAtMaximumMinute()
        {
            var result = Plan(Pallets, long.MaxValue - 1, long.MaxValue, new[] { ("A", 2L) });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(0, result.Schedule.Count);
            Assert.AreEqual(1, result.DeferredIds.Count);
            Assert.AreEqual("A", result.DeferredIds[0]);
        }

        [Test]
        public void EmptyQueueAndZeroDuration()
        {
            Assert.AreEqual(Outcome.Success, Plan(Pallets, 0, 0, new (string, long)[0]).Status);
            var result = Plan(Pallets, 5, 5, new[] { ("A", 0L) });
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(("A", 5L, 5L), result.Schedule[0]);
        }
    }
}
