using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LibraryHoldQueue;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs, quantities and simulation minutes.
    public class B3301Tests
    {
        [Test]
        public void ExpiryTransfersLastCopyAtIssueMinute()
        {
            var holds = new[] { new Hold("A", 0, 10), new Hold("B", 2, 20) };
            var before = Allocate(Feature.Pallets, 1, 9, holds);
            Assert.AreEqual(new[] { "A" }, before.ServedIds);
            Assert.AreEqual(new[] { "B" }, before.WaitingIds);
            var at = Allocate(Feature.Pallets, 1, 10, holds);
            Assert.AreEqual(Outcome.Success, at.Status);
            Assert.AreEqual(new[] { "B" }, at.ServedIds);
            Assert.IsEmpty(at.WaitingIds);
        }

        [Test]
        public void OrdersActiveHoldsWithoutChangingInput()
        {
            var holds = new[] { new Hold("a", 5, 20), new Hold("Z", 5, 20),
                new Hold("first", 2, 20), new Hold("cancel", 1, 20, true),
                new Hold("future", 11, 20), new Hold("now", 10, 20) };
            var original = (Hold[])holds.Clone();
            var result = Allocate(Feature.Pallets, 2, 10, holds);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(new[] { "first", "Z" }, result.ServedIds);
            Assert.AreEqual(new[] { "a", "now" }, result.WaitingIds);
            Assert.AreEqual(original, holds);
        }

        [Test]
        public void NoAllocationRetainsOnlyActiveWaitingIds()
        {
            var holds = new[] { new Hold("B", 1, 3), new Hold("A", 0, 3) };
            var zero = Allocate(Feature.Pallets, 0, 1, holds);
            Assert.AreEqual(Outcome.NoSolution, zero.Status);
            Assert.IsEmpty(zero.ServedIds);
            Assert.AreEqual(new[] { "A", "B" }, zero.WaitingIds);
            var expired = Allocate(Feature.Pallets, 1, 3, holds);
            Assert.AreEqual(Outcome.NoSolution, expired.Status);
            Assert.IsEmpty(expired.WaitingIds);
        }

        [Test]
        public void RejectsInvalidInputWithoutPartialResults()
        {
            var valid = new Hold("A", 0, 2);
            Assert.AreEqual(Outcome.InvalidData, Allocate(Feature.Pallets, -1, 1, new[] { valid }).Status);
            Assert.AreEqual(Outcome.InvalidData, Allocate(Feature.Pallets, 1, -1, new[] { valid }).Status);
            Assert.AreEqual(Outcome.InvalidData, Allocate(Feature.Pallets, 1, 1, null).Status);
            foreach (var bad in new[] { default(Hold), new Hold("", 0, 2), new Hold(" ", 0, 2),
                valid, new Hold("B", -1, 2), new Hold("B", 2, 2), new Hold("B", 3, 2) })
            {
                var result = Allocate(Feature.Pallets, 1, 1, new[] { valid, bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsEmpty(result.ServedIds);
                Assert.IsEmpty(result.WaitingIds);
            }
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Allocate(null, -1, -1, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, unknown.Status);
            Assert.IsEmpty(unknown.ServedIds);
            Assert.IsEmpty(unknown.WaitingIds);
            var incompatible = Allocate(Feature.None, -1, -1, null);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, incompatible.Status);
            Assert.IsEmpty(incompatible.ServedIds);
            Assert.IsEmpty(incompatible.WaitingIds);
        }

        [Test]
        public void MaximumStockAndMinutesDoNotOverflow()
        {
            var holds = new[] { new Hold("B", long.MaxValue - 1, long.MaxValue),
                new Hold("A", 0, long.MaxValue) };
            var result = Allocate(Feature.Pallets, int.MaxValue, long.MaxValue - 1, holds);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(new[] { "A", "B" }, result.ServedIds);
            Assert.IsEmpty(result.WaitingIds);
        }
    }
}
