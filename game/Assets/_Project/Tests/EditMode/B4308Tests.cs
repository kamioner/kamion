using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StageFreightSetup;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times are synthetic simulation minutes.
    public class B4308Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void Verify(Result result, Status state, long? latest = null, long? slack = null)
        {
            Assert.AreEqual(state, result.State);
            Assert.AreEqual(latest, result.LatestUnloadStart);
            Assert.AreEqual(slack, result.SlackMinutes);
        }

        [Test]
        public void ForkAndJoinWaitsForLongerBranch()
        {
            var join = new Stage("join", 4, "z", "a");
            var stages = new[] { join, new Stage("a", 3, "base"),
                new Stage("base", 5), new Stage("z", 8, "base") };
            Verify(Calculate(Pallets | CargoFit.Feature.Refrigeration, 70, 100, 6, stages),
                Status.Feasible, 77, 7);
            Assert.AreEqual(join, stages[0]);
            Assert.AreEqual("z", join.Predecessors[0]);
        }

        [Test]
        public void ExactDeadlineAndLateArrival()
        {
            var stages = new[] { new Stage("A", 5), new Stage("a", 5) };
            Verify(Calculate(Pallets, 8, 15, 2, stages), Status.Feasible, 8, 0);
            Verify(Calculate(Pallets, 9, 15, 2, stages), Status.NoSolution, 8, -1);
            Verify(Calculate(Pallets, 0, 6, 2, stages), Status.NoSolution, null, -1);
        }

        [Test]
        public void UnknownSkipsValidation()
        {
            Verify(Calculate(null, -1, -1, -1, null), Status.Unknown);
            Verify(Calculate((CargoFit.Feature)16, -1, -1, -1, null), Status.Unknown);
        }

        [Test]
        public void IncompatibleSkipsValidation()
        {
            Verify(Calculate(CargoFit.Feature.None, -1, -1, -1, null), Status.Incompatible);
        }

        [Test]
        public void DisconnectedCycle()
        {
            Verify(Calculate(Pallets, 0, 1, 0, new[] { new Stage("free", 2),
                new Stage("a", 1, "b"), new Stage("b", 1, "a") }), Status.InvalidData);
        }

        [Test]
        public void MissingPredecessor()
        {
            Verify(Calculate(Pallets, 0, 10, 1, new[] { new Stage("a", 1, "A") }), Status.InvalidData);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var a = new Stage("a", 1);
            foreach (var bad in new Stage[] { null, a, new Stage(" ", 1), new Stage(null, 1),
                new Stage("b", -1), new Stage("b", 1, ""), new Stage("b", 1, null) })
                Verify(Calculate(Pallets, 0, 10, 1, new[] { a, bad }), Status.InvalidData);
            Verify(Calculate(Pallets, 0, 10, 1, null), Status.InvalidData);
        }

        [Test]
        public void InvalidTimes()
        {
            var empty = new Stage[0];
            Verify(Calculate(Pallets, -1, 0, 0, empty), Status.InvalidData);
            Verify(Calculate(Pallets, 0, -1, 0, empty), Status.InvalidData);
            Verify(Calculate(Pallets, 0, 0, -1, empty), Status.InvalidData);
        }

        [Test]
        public void DurationAndSlackBounds()
        {
            const long max = long.MaxValue;
            Verify(Calculate(Pallets, 0, max, max, new Stage[0]), Status.Feasible, 0, 0);
            Verify(Calculate(Pallets, 0, max, max, new[] { new Stage("a", 1) }), Status.InvalidData);
            Verify(Calculate(Pallets, max, 0, 1, new Stage[0]), Status.NoSolution, null, long.MinValue);
            Verify(Calculate(Pallets, max, 0, 2, new Stage[0]), Status.InvalidData);
        }
    }
}
