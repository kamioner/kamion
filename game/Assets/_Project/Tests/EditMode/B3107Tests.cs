using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.IceCreamStopOrder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times and IDs are synthetic.
    public class B3107Tests
    {
        private const Feature Both = Feature.Pallets | Feature.Refrigeration;
        private static readonly Stop A = new Stop("A", 0, 3, 15);
        private static readonly Stop B = new Stop("B", 0, 2, 10);

        [Test]
        public void WaitingChangesWinner()
        {
            var early = Choose(Both, 0, A, B, 2, 4, 3, 7);
            Assert.AreEqual(Status.Success, early.State);
            Assert.AreEqual(("A", "B", 0L, 10L), Values(early.AB.Value));
            Assert.AreEqual(("B", "A", 1L, 16L), Values(early.BA.Value));
            Assert.AreEqual(early.AB, early.Best);

            var late = Choose(Both, 0, new Stop("A", 14, 3, 15), B, 2, 4, 3, 7);
            Assert.AreEqual(("A", "B", 14L, 22L), Values(late.AB.Value));
            Assert.AreEqual(("B", "A", 2L, 17L), Values(late.BA.Value));
            Assert.AreEqual(late.BA, late.Best);
        }

        private static (string, string, long, long) Values(Score s) =>
            (s.FirstId, s.SecondId, s.LateMinutes, s.FinishedAt);

        [Test]
        public void CargoGatePrecedesRouteValidation()
        {
            Gate(null, Status.Unknown);
            Gate(Feature.None, Status.Incompatible);
            Gate(Feature.Pallets, Status.Incompatible);
            Gate(Feature.Refrigeration, Status.Incompatible);
        }

        private static void Gate(Feature? declared, Status expected)
        {
            var result = Choose(declared, 0, A, B, 2, 4, 3, 7);
            Assert.AreEqual(expected, result.State);
            Assert.IsNull(result.Best);
            Assert.IsNull(result.AB);
            Assert.IsNull(result.BA);
            Assert.AreEqual(expected, Choose(declared, 0, default, B, -1, 4, 3, 7).State);
        }

        [Test]
        public void InvalidDataAndOverflow()
        {
            Assert.AreEqual(Status.InvalidInput, Choose(Both, 0, new Stop(" ", 0, 0, 0), B, 0, 0, 0, 0).State);
            Assert.AreEqual(Status.InvalidInput, Choose(Both, 0, A, A, 0, 0, 0, 0).State);
            Assert.AreEqual(Status.InvalidInput, Choose(Both, 0, new Stop("A", 0, -1, 0), B, 0, 0, 0, 0).State);
            Assert.AreEqual(Status.InvalidInput, Choose(Both, 0, A, B, 0, 0, -1, 0).State);
            Assert.AreEqual(Status.InvalidInput, Choose(Both, long.MaxValue, A, B, 1, 0, 0, 0).State);
            Assert.AreEqual(Status.InvalidInput, Choose(Both, long.MaxValue / 2, A, B, 2, 4, 30, 7).State);
        }

        [Test]
        public void MissingLegs()
        {
            var none = Choose(Both, 0, A, B, null, 4, 3, null);
            Assert.AreEqual(Status.NoSolution, none.State);
            Assert.IsNull(none.Best);
            var one = Choose(Both, 0, A, B, null, 4, 3, 7);
            Assert.IsNull(one.AB);
            Assert.AreEqual("B", one.Best.Value.FirstId);
        }

        [Test]
        public void RankingUsesDelayThenFinishThenOrdinalId()
        {
            var urgent = new Stop("B", 0, 2, 2);
            Assert.AreEqual("B", Choose(Both, 0, A, urgent, 0, 0, 0, 7).Best.Value.FirstId);
            Assert.AreEqual("B", Choose(Both, 0, A, B, 0, 0, 1, 0).Best.Value.FirstId);
            var lower = new Stop("a", 0, 3, 15);
            Assert.AreEqual("B", Choose(Both, 0, lower, B, 0, 0, 0, 0).Best.Value.FirstId);
            Assert.AreEqual("B", Choose(Both, 0, B, lower, 0, 0, 0, 0).Best.Value.FirstId);
        }
    }
}
