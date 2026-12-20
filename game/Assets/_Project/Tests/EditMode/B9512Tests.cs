using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PotteryRunBackhaul;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all example loads, capacities and routes.
    public class B9512Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SkipsWholeRacksInRequestOrderAndKeepsEarlierPickups()
        {
            var route = new[]
            {
                new Stop("Z", 50, 3, new Rack("z", 30, 1), new Rack("b", 21, 1),
                    new Rack("c", 1, 3), new Rack("a", 20, 2)),
                new Stop("A", 50, 1, new Rack("d", 51, 1), new Rack("e", 40, 1))
            };
            var result = Calculate(Pallets, 100, 4, 100, 4, route);
            Assert.That(result.Verdict, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.Completed));
            Assert.That(result.Plan.Accepted, Is.EqualTo(new[] { "z", "a", "e" }));
            Assert.That(result.Plan.Left, Is.EqualTo(new[] { "b", "c", "d" }));
            Assert.That(result.Plan.States, Is.EqualTo(new[] { ("Z", 100L, 4), ("A", 90L, 4) }));
        }

        [Test]
        public void ReusesSpaceImmediatelyWithoutOverflow()
        {
            var result = Calculate(Pallets, long.MaxValue, int.MaxValue, long.MaxValue, int.MaxValue,
                new[] { new Stop("S", 1, 1, new Rack("m", 2, 1),
                    new Rack("s", 1, 2), new Rack("ok", 1, 1)) });
            Assert.That(result.Plan.Accepted, Is.EqualTo(new[] { "ok" }));
            Assert.That(result.Plan.Left, Is.EqualTo(new[] { "m", "s" }));
            Assert.That(result.Plan.States, Is.EqualTo(new[] { ("S", long.MaxValue, int.MaxValue) }));
        }

        [Test]
        public void UnknownDeclarationStopsBeforeValidation()
        {
            var result = Calculate(null, 0, 0, 0, 0, null);
            Assert.That(result.Verdict, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(result.Status, Is.EqualTo(Outcome.NotEvaluated));
            Assert.That(result.Plan, Is.Null);
        }

        [Test]
        public void ExplicitNoPalletsHasNoPlan()
        {
            var result = Calculate(CargoFit.Feature.None, 1, 1, 1, 1, new[] { new Stop("s", 1, 1) });
            Assert.That(result.Verdict, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.NotEvaluated));
            Assert.That(result.Plan, Is.Null);
        }

        [Test]
        public void RejectsMalformedDefinitions()
        {
            var rack = new Rack("R", 1, 1);
            var first = new Stop("a", 1, 1, rack);
            foreach (var bad in new[]
            {
                new Stop("a", 0, 0), new Stop("b", 0, 0, rack), new Stop(" ", 0, 0),
                new Stop("b", -1, 0), new Stop("b", 0, 0, null),
                new Stop("b", 0, 0, new Rack("x", 0, 1)),
                new Stop("b", 0, 0, new Rack("x", 1, -1))
            })
            {
                var result = Calculate(Pallets, 1, 1, 1, 1, new[] { first, bad });
                Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
                Assert.That(result.Plan, Is.Null);
            }
            Assert.That(Calculate(Pallets, 0, 1, 0, 0, new[] { first }).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Calculate(Pallets, 1, 1, -1, 1, new[] { first }).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Calculate(Pallets, 1, 1, 1, 1, null).Status, Is.EqualTo(Outcome.InvalidData));
        }

        [Test]
        public void CannotUnloadReturnsOrDepartOverCapacity()
        {
            var route = new[] { new Stop("a", 1, 1, new Rack("R", 1, 1)), new Stop("b", 1, 1) };
            var result = Calculate(Pallets, 1, 1, 1, 1, route);
            Assert.That(result.Status, Is.EqualTo(Outcome.Infeasible));
            Assert.That(result.Plan, Is.Null);
            Assert.That(Calculate(Pallets, 1, 1, 2, 2, route).Status, Is.EqualTo(Outcome.Infeasible));
        }

        [Test]
        public void RepeatableWithoutChangingInputs()
        {
            var requests = new[] { new Rack("z", 1, 1), new Rack("Z", 1, 1) };
            var route = new[] { new Stop("b", 1, 1, requests), new Stop("a", 0, 0) };
            var before = (Stop[])route.Clone();
            var original = (Rack[])requests.Clone();
            var first = Calculate(Pallets, 1, 1, 1, 1, route).Plan;
            var second = Calculate(Pallets, 1, 1, 1, 1, route).Plan;
            Assert.That(route, Is.EqualTo(before));
            Assert.That(requests, Is.EqualTo(original));
            Assert.That(first.Accepted, Is.EqualTo(new[] { "z" }));
            Assert.That(second.Accepted, Is.EqualTo(first.Accepted));
            Assert.That(second.Left, Is.EqualTo(first.Left));
            Assert.That(second.States, Is.EqualTo(first.States));
        }
    }
}
