using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StageTourSetup;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // Wszystkie dane prób: WORKING_VALUE.
    public class B3211Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void ParallelPartsWaitForLaterEnd()
        {
            var dependencies = new[] { "a", "Z" };
            var tasks = new[] { new Task("test", 5, dependencies), new Task("a", 12),
                new Task("Z", 20), new Task("B", 20) };
            var plan = Plan(Pallets, 100, 130, tasks);
            Assert.AreEqual(Status.Ready, plan.State);
            Assert.AreEqual(112L, plan.Ends["a"]);
            Assert.AreEqual(120L, plan.Ends["Z"]);
            Assert.AreEqual(120L, plan.Ends["B"]);
            Assert.AreEqual(125L, plan.Ends["test"]);
            Assert.AreEqual(125L, plan.ReadyAt);
            Assert.AreEqual(5L, plan.Margin);
            Assert.AreEqual("B,Z,a,test", string.Join(",", plan.Ends.Keys));
            Assert.AreEqual("test", tasks[0].Id);
            Assert.AreEqual("a,Z", string.Join(",", dependencies));
        }

        [Test]
        public void DeadlineAndLatePlan()
        {
            var tasks = new[] { new Task("A", 8), new Task("B", 0, "A") };
            var exact = Plan(Pallets, 10, 18, tasks);
            Assert.AreEqual(Status.Ready, exact.State);
            Assert.AreEqual(0L, exact.Margin);
            var late = Plan(Pallets, 10, 15, tasks);
            Assert.AreEqual(Status.Late, late.State);
            Assert.AreEqual(Error.None, late.Problem);
            Assert.AreEqual(18L, late.Ends["B"]);
            Assert.AreEqual(-3L, late.Margin);
        }

        [Test]
        public void CargoBeforeValidation()
        {
            var unknown = Plan(null, 10, 0, null);
            var incompatible = Plan(Feature.None, 10, 0, null);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.AreEqual(Status.Incompatible, incompatible.State);
            Assert.AreEqual(null, unknown.Ends);
            Assert.AreEqual(null, incompatible.Margin);
        }

        private static void Reject(Error error, Result result)
        {
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.AreEqual(error, result.Problem);
            Assert.AreEqual(null, result.Ends);
            Assert.AreEqual(null, result.ReadyAt);
            Assert.AreEqual(null, result.Margin);
        }

        [Test]
        public void InvalidGraph()
        {
            Reject(Error.Cycle, Plan(Pallets, 0, 5, new[] {
                new Task("A", 1, "B"), new Task("B", 1, "A"), new Task("C", 1) }));
            Reject(Error.UnknownPredecessor, Plan(Pallets, 0, 5, new[] { new Task("A", 1, "a") }));
            Reject(Error.DuplicateId, Plan(Pallets, 0, 5, new[] { new Task("A", 1), new Task("A", 2) }));
        }

        [Test]
        public void InvalidInputsAndOverflow()
        {
            Reject(Error.InvalidTask, Plan(Pallets, 0, 5, null));
            Reject(Error.InvalidTask, Plan(Pallets, 0, 5, new Task[0]));
            Reject(Error.InvalidTask, Plan(Pallets, 0, 5, new[] { new Task(" ", 1) }));
            Reject(Error.InvalidTask, Plan(Pallets, 0, 5, new[] { new Task("A", -1) }));
            Reject(Error.InvalidTask, Plan(Pallets, 0, 5, new[] { new Task("A", 1, "") }));
            Reject(Error.InvalidWindow, Plan(Pallets, 5, 4, new[] { new Task("A", 1) }));
            Reject(Error.Overflow, Plan(Pallets, 0, long.MaxValue, new[] {
                new Task("A", long.MaxValue), new Task("B", 1, "A") }));
        }
    }
}
