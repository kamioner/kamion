using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrienteerClosure;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic route memberships and simulation minutes.
    public class B8010Tests
    {
        const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        static Route AtPoint(string id, long? minute) =>
            new Route(id, new[] { "P" }, minute);

        [Test]
        public void LatestRelatedConfirmationCrossesMidnight()
        {
            var routes = new[] { new Route("A", new[] { "Q", "P" }, 1439),
                AtPoint("B", 1420), new Route("C", new[] { "Q" }, 1600),
                new Route("D", new[] { "p" }, null) };
            var result = Evaluate(Load | CargoFit.Feature.LooseBulk, "P", 6, routes);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            var op = result.Operation.Value;
            Assert.AreEqual(Status.Ready, op.State);
            Assert.AreEqual(1439L, op.LatestConfirmation);
            Assert.AreEqual(1445L, op.PickupMinute);
            Assert.AreEqual(0, op.BlockingRoutes.Count);
        }

        [Test]
        public void OneOpenRouteBlocksDespiteLaterUnrelatedClosure()
        {
            var routes = new[] { AtPoint("A", 10), AtPoint("B", null),
                new Route("C", new[] { "Q" }, 90) };
            var op = Evaluate(Load, "P", 5, routes).Operation.Value;
            Assert.AreEqual(Status.Blocked, op.State);
            Assert.AreEqual(10L, op.LatestConfirmation);
            Assert.IsNull(op.PickupMinute);
            CollectionAssert.AreEqual(new[] { "B" }, op.BlockingRoutes);
        }

        [Test]
        public void AllOpenRepeatablySortedWithoutChangingInput()
        {
            var points = new[] { "Q", "P" };
            var routes = new[] { new Route("a", points, null), AtPoint("Z", null) };
            for (int i = 0; i < 2; i++)
            {
                var op = Evaluate(Load, "P", 0, routes).Operation.Value;
                Assert.AreEqual(Status.Blocked, op.State);
                Assert.IsNull(op.LatestConfirmation);
                Assert.IsNull(op.PickupMinute);
                CollectionAssert.AreEqual(new[] { "Z", "a" }, op.BlockingRoutes);
                Assert.AreEqual("a", routes[0].Id);
                CollectionAssert.AreEqual(new[] { "Q", "P" }, points);
            }
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)8 })
            {
                var unknown = Evaluate(declared, null, -1, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
                Assert.IsNull(unknown.Operation);
            }
            var missing = Evaluate(CargoFit.Feature.None, null, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.IsNull(missing.Operation);
        }

        static void Invalid(string point, long duration, params Route[] routes)
        {
            var op = Evaluate(Load, point, duration, routes).Operation.Value;
            Assert.AreEqual(Status.InvalidData, op.State);
            Assert.IsNull(op.PickupMinute);
        }

        [Test]
        public void RejectsMissingAndDuplicateDefinitions()
        {
            Invalid(" ", 0, AtPoint("A", 1));
            Invalid("P", 0, null);
            Invalid("P", 0);
            Invalid("Q", 0, AtPoint("A", 1));
            Invalid("P", 0, AtPoint(null, 1));
            Invalid("P", 0, AtPoint("A", null), AtPoint("A", 2));
            Invalid("P", 0, new Route("A", null, 1));
            Invalid("P", 0, new Route("A", new string[0], 1));
            Invalid("P", 0, new Route("A", new[] { "P", " " }, 1));
            Invalid("P", 0, new Route("A", new[] { "P", "P" }, 1));
        }

        [Test]
        public void MinuteLimitsAndOverflow()
        {
            Invalid("P", -1, AtPoint("A", 0));
            Invalid("P", 0, AtPoint("A", -1));
            Invalid("P", 1, AtPoint("A", long.MaxValue));
            Assert.AreEqual(long.MaxValue, Evaluate(Load, "P", 1,
                new[] { AtPoint("A", long.MaxValue - 1) }).Operation.Value.PickupMinute);
            Assert.AreEqual(0L, Evaluate(Load, "P", 0,
                new[] { AtPoint("A", 0) }).Operation.Value.PickupMinute);
        }
    }
}
