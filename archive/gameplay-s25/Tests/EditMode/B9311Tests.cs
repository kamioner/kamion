using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RegattaFlagRecall;
using static Game.Gameplay.RegattaFlagRecall.Movement;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional batches, stations and quantities.
    public class B9311Tests
    {
        [Test]
        public void ResolvesOnlyOutstandingStationsInOrdinalOrder()
        {
            var history = new[]
            {
                new Entry("P", "a", Issue, 5),
                new Entry("p", "a", Issue, 9),
                new Entry("P", "Z", Issue, 2),
                new Entry("P", "a", Return, 3),
                new Entry("P", "Z", Issue, 4)
            };
            var snapshot = (Entry[])history.Clone();
            var first = Resolve(Pallets, "P", history);
            var second = Resolve(Pallets, "P", history);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            Assert.AreEqual(Outcome.Success, first.Status);
            Assert.AreEqual(new[] { ("Z", 6L), ("a", 2L) }, first.Pickups);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Pickups, second.Pickups);
            Assert.AreEqual(snapshot, history);
        }

        [Test]
        public void ReturnBeforeIssueCannotBeOffsetLater()
        {
            Reject(Outcome.Infeasible, new Entry("P", "A", Return, 1),
                new Entry("P", "A", Issue, 1));
        }

        [Test]
        public void OtherBalancesCannotCoverAnExcessReturn()
        {
            Reject(Outcome.Infeasible, new Entry("P", "A", Issue, 3),
                new Entry("P", "B", Issue, 2), new Entry("Q", "A", Issue, 2),
                new Entry("P", "A", Return, 2), new Entry("P", "A", Return, 2));
            Reject(Outcome.Infeasible, new Entry("P", "A", Issue, 3),
                new Entry("Q", "A", Return, 1));
        }

        [Test]
        public void ExactReturnLeavesNoPickup()
        {
            var result = Resolve(Pallets, "P", new[] {
                new Entry("P", "A", Issue, long.MaxValue),
                new Entry("P", "A", Return, long.MaxValue) });
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(0, result.Pickups.Count);
        }

        [Test]
        public void RejectsOverflowAtIssue()
        {
            Reject(Outcome.InvalidData, new Entry("P", "A", Issue, long.MaxValue),
                new Entry("P", "A", Issue, 1));
        }

        [Test]
        public void RejectsMalformedEntriesAndMissingReferences()
        {
            Reject(Outcome.InvalidData, null);
            Reject(Outcome.InvalidData, new Entry("Q", "A", Issue, 1));
            Reject(Outcome.InvalidData, new Entry(null, "A", Issue, 1));
            Reject(Outcome.InvalidData, new Entry("P", " ", Issue, 1));
            Reject(Outcome.InvalidData, new Entry("P", "A", Issue, 0));
            Reject(Outcome.InvalidData, new Entry("P", "A", Return, -1));
            Reject(Outcome.InvalidData, new Entry("P", "A", (Movement)99, 1));
            Assert.AreEqual(Outcome.InvalidData, Resolve(Pallets, " ",
                new[] { new Entry("P", "A", Issue, 1) }).Status);
        }

        [Test]
        public void ChecksCargoBeforeHistory()
        {
            var unknown = Resolve(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.CargoBlocked, unknown.Status);
            Assert.IsNull(unknown.Pickups);
            var blocked = Resolve(None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Outcome.CargoBlocked, blocked.Status);
            Assert.IsNull(blocked.Pickups);
        }

        private static void Reject(Outcome expected, params Entry[] history)
        {
            var result = Resolve(Pallets, "P", history);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Pickups);
        }
    }
}
