using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PotteryRunRelease;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional rack and continuous simulation minutes.
    public class B9509Tests
    {
        [Test]
        public void LongestWaitCrossesMidnight()
        {
            var result = Evaluate(Feature.Pallets, new[] {
                new Batch("A", 1430, 40, 1435), new Batch("B", 1440, 5, 1460) });
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Ready, result.State);
            Assert.AreEqual(1470L, result.PickupMinute);
            Assert.IsEmpty(result.MissingApprovals);
        }

        [TestCase(110, 110)]
        [TestCase(111, 111)]
        public void ApprovalAtOrAfterWait(long approval, long expected)
        {
            var result = Evaluate(Feature.Pallets, new[] { new Batch("A", 100, 10, approval) });
            Assert.AreEqual(expected, result.PickupMinute);
        }

        [Test]
        public void OneMissingBlocksEntireRack()
        {
            var result = Evaluate(Feature.Pallets, new[] {
                new Batch("A", 0, 0, 0), new Batch("B", 0, 0, null) });
            Assert.AreEqual(Status.AwaitingApproval, result.State);
            Assert.IsNull(result.PickupMinute);
            CollectionAssert.AreEqual(new[] { "B" }, result.MissingApprovals);
        }

        [Test]
        public void MissingIdsAreOrdinalAndInputIsUnchanged()
        {
            var rack = new[] { new Batch("a", 2, 1, null), new Batch("Z", 1, 2, null) };
            var snapshot = (Batch[])rack.Clone();
            var first = Evaluate(Feature.Pallets, rack);
            var second = Evaluate(Feature.Pallets, rack);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, first.MissingApprovals);
            CollectionAssert.AreEqual(first.MissingApprovals, second.MissingApprovals);
            CollectionAssert.AreEqual(snapshot, rack);
        }

        [TestCase(true, Verdict.Unknown)]
        [TestCase(false, Verdict.Incompatible)]
        public void CargoCheckPrecedesValidation(bool unknown, Verdict expected)
        {
            var result = Evaluate(unknown ? (Feature?)null : Feature.None, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Status.CargoBlocked, result.State);
            Assert.IsNull(result.PickupMinute);
            Assert.IsNull(result.MissingApprovals);
        }

        [Test]
        public void InvalidRackHasNoPartialResult()
        {
            var batch = new Batch("A", 0, 0, null);
            foreach (var rack in new Batch[][] {
                null, new Batch[0], new[] { batch, batch }, new[] { default(Batch) },
                new[] { new Batch(" ", 0, 0, null) }, new[] { new Batch("A", -1, 0, null) },
                new[] { new Batch("A", 0, -1, null) }, new[] { new Batch("A", 1, 0, 0) },
                new[] { batch, new Batch("B", long.MaxValue, 1, null) } })
            {
                var result = Evaluate(Feature.Pallets, rack);
                Assert.AreEqual(Status.InvalidData, result.State);
                Assert.IsNull(result.PickupMinute);
                Assert.IsNull(result.MissingApprovals);
            }
        }

        [Test]
        public void LastRepresentableMinuteIsValid()
        {
            var rack = new[] { new Batch("A", long.MaxValue - 1, 1, long.MaxValue) };
            Assert.AreEqual(long.MaxValue, Evaluate(Feature.Pallets, rack).PickupMinute);
        }
    }
}
