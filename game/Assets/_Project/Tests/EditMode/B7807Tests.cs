using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MiniGolfGate;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes.
    public class B7807Tests
    {
        private const Feature Pallets = Feature.Pallets;

        private static Gate Lane(string id, long travel, long duration, params Window[] blocks)
            => new Gate(id, travel, duration, new Window(1440, 1460), blocks);

        [Test]
        public void LaterArrivalWinsByFinishAcrossMidnight()
        {
            var result = Plan(Pallets | Feature.Refrigeration, 1430,
                new[] { Lane("A", 1, 15), Lane("B", 8, 4), Lane("C", 16, 1) });
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            var trip = result.Trip.Value;
            Assert.AreEqual("B", trip.GateId);
            Assert.AreEqual(1438L, trip.Arrival);
            Assert.AreEqual(1440L, trip.Start);
            Assert.AreEqual(1444L, trip.End);
            Assert.AreEqual(2L, trip.WaitMinutes);
        }

        [Test]
        public void OverlapsAndNestedBlocksLeaveExactClosingSlot()
        {
            var blocks = new[] { new Window(1446, 1455), new Window(1442, 1449),
                new Window(1443, 1444) };
            var gates = new[] { Lane("a", 0, 5, blocks), Lane("Z", 0, 5, blocks) };
            var first = Plan(Pallets, 1440, gates);
            Assert.AreEqual("Z", first.Trip.Value.GateId);
            Assert.AreEqual(15L, first.Trip.Value.WaitMinutes);
            Assert.AreEqual(1460L, first.Trip.Value.End);
            Assert.AreEqual(first, Plan(Pallets, 1440, gates));
            Assert.AreEqual(first, Plan(Pallets, 1440, new[] { gates[1], gates[0] }));
            Assert.AreEqual("a", gates[0].Id);
            Assert.AreEqual(1446L, blocks[0].From);
            Assert.AreEqual(1442L, blocks[1].From);
        }

        [Test]
        public void TouchingBothClosuresIsAllowed()
        {
            var gate = Lane("A", 3, 5, new Window(1440, 1443), new Window(1448, 1460));
            var trip = Plan(Pallets, 1440, new[] { gate }).Trip.Value;
            Assert.AreEqual(0L, trip.WaitMinutes);
            Assert.AreEqual(1448L, trip.End);
        }

        [Test]
        public void CannotCombineFreeFragments()
        {
            var gate = Lane("A", 0, 8, new Window(1447, 1453));
            var result = Plan(Pallets, 1440, new[] { gate });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Trip);
            Assert.AreEqual(Outcome.Infeasible, Plan(Pallets, 0, new Gate[0]).Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            AssertBlocked(null, Verdict.Unknown);
            AssertBlocked((Feature)8, Verdict.Unknown);
            AssertBlocked(Feature.None, Verdict.Incompatible);
        }

        private static void AssertBlocked(Feature? declared, Verdict expected)
        {
            var result = Plan(declared, -1, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Trip);
        }

        [Test]
        public void InvalidDefinitionsDiscardEarlierCandidate()
        {
            var good = Lane("A", 1, 2);
            Invalid(-1, good);
            Invalid(0, null);
            Invalid(0, good, good);
            Invalid(0, good, Lane(" ", 0, 1));
            Invalid(0, Lane(null, 0, 1));
            Invalid(0, Lane("B", -1, 1));
            Invalid(0, Lane("B", 0, 0));
            Invalid(0, Lane("B", 0, 1, null));
            Invalid(0, Lane("B", 0, 1, new Window(4, 4)));
            Invalid(0, Lane("B", 0, 1, new Window(-1, 3)));
            Invalid(0, new Gate("B", 0, 1, new Window(3, 2), new Window[0]));
        }

        private static void Invalid(long departure, params Gate[] gates)
        {
            var result = Plan(Pallets, departure, gates);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Trip);
        }

        [Test]
        public void OverflowingArrivalAndInsufficientTimeAreDistinct()
        {
            const long last = long.MaxValue;
            Invalid(last, Lane("A", 1, 1));
            var gates = new[] { new Gate("B", 0, 2, new Window(last - 2, last), new Window[0]) };
            Assert.AreEqual(last, Plan(Pallets, last - 2, gates).Trip.Value.End);
            Assert.AreEqual(Outcome.Infeasible, Plan(Pallets, last - 1, gates).Status);
        }
    }
}
