using NUnit.Framework;
using static Game.Gameplay.ReceiptDecisionTrail;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B2014Tests
    {
        [Test]
        public void CargoCheckPrecedesReplay()
        {
            Assert.AreEqual(Status.Unknown, Evaluate(null, null, -1, false, true).Outcome);
            Assert.AreEqual(Status.Incompatible, Evaluate(F.None, null, -1, false, true).Outcome);
            Assert.AreEqual(Status.InvalidInput, Evaluate(F.Pallets, null, -1, false, true).Outcome);
        }

        [Test]
        public void FirstDecisionWithoutOpeningWinsByNumber()
        {
            var rows = new[] { new Entry(5, "B", Action.Dismiss, 20), new Entry(2, "A", Action.Accept, 10) };
            var result = Evaluate(F.Pallets, rows, 100, false, true);
            Assert.AreEqual(Status.InvalidTransition, result.Outcome);
            Assert.AreEqual(2L, result.Error?.Number);
            Assert.AreEqual(State.Unseen, result.Previous);
            Assert.IsEmpty(result.Pending);
        }

        [Test]
        public void ReopeningAfterDismissalResetsAgeOnlyWhenAllowed()
        {
            var rows = new[]
            {
                new Entry(3, "A", Action.Reopen, 70),
                new Entry(1, "A", Action.Open, 10),
                new Entry(2, "A", Action.Dismiss, 30)
            };
            var result = Evaluate(F.Pallets, rows, 100, false, true);
            Assert.AreEqual(Status.Complete, result.Outcome);
            Assert.AreEqual(1, result.Pending.Count);
            Assert.AreEqual(("A", 30L), result.Pending[0]);
            Assert.AreEqual(3L, rows[0].Number);
            Assert.AreEqual(Status.InvalidTransition, Evaluate(F.Pallets, rows, 100, false, false).Outcome);
        }

        [Test]
        public void AcceptanceClosesOnlyMatchingOrdinalId()
        {
            var rows = new[] { new Entry(1, "a", Action.Open, 0), new Entry(long.MaxValue, "A", Action.Open, long.MaxValue) };
            var result = Evaluate(F.Pallets, rows, long.MaxValue, false, true);
            Assert.AreEqual(("A", 0L), result.Pending[0]);
            Assert.AreEqual(("a", long.MaxValue), result.Pending[1]);
            rows[1] = new Entry(2, "a", Action.Accept, 1);
            var closed = Evaluate(F.Pallets, rows, 1, false, true);
            Assert.AreEqual(Status.Complete, closed.Outcome);
            Assert.IsEmpty(closed.Pending);
        }

        [Test]
        public void RejectsDuplicateNumbersInvalidActionsAndBadTimes()
        {
            var first = new Entry(1, "A", Action.Open, 5);
            foreach (var second in new[] { first, new Entry(2, "A", (Action)(-1), 5),
                new Entry(2, "A", Action.Accept, 4), new Entry(2, "A", Action.Accept, 11) })
                Assert.AreEqual(Status.InvalidInput, Evaluate(F.Pallets, new[] { first, second }, 10, false, true).Outcome);
        }
    }
}
