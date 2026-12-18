using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ApiaryPickup;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic routes in simulation minutes.
    public class B4201Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void WaitingPropagatesAndExactClosingIsAllowed()
        {
            var route = new[] { new Stop("Z", 5, 30, 34, 4), new Stop("A", 3, 0, 39, 2) };
            var original = (Stop[])route.Clone();
            var result = Plan(Pallets | CargoFit.Feature.Refrigeration, 10, route);

            Assert.That(result.Status, Is.EqualTo(Outcome.Feasible));
            Assert.That(result.Starts, Is.EqualTo(new long[] { 30, 37 }));
            Assert.That(result.FirstLateId, Is.Null);
            Assert.That(result.LateMinutes, Is.Zero);
            Assert.That(route, Is.EqualTo(original));
        }

        [Test]
        public void FirstMissUsesFinishAndRouteOrder()
        {
            var result = Plan(Pallets, 10, new[] {
                new Stop("B", 2, 0, 15, 3),
                new Stop("Z", 1, 0, 17, 3),
                new Stop("A", 0, 0, 10, 0)
            });
            Assert.That(result.Status, Is.EqualTo(Outcome.Late));
            Assert.That(result.Starts, Is.EqualTo(new long[] { 12, 16, 19 }));
            Assert.That(result.FirstLateId, Is.EqualTo("Z"));
            Assert.That(result.LateMinutes, Is.EqualTo(2L));
        }

        [Test]
        public void OrdinalIdsAndMaximumMinuteAreValid()
        {
            var result = Plan(Pallets, 0, new[] {
                new Stop("A", 0, 0, 0, 0),
                new Stop("a", long.MaxValue, 0, long.MaxValue, 0)
            });
            Assert.That(result.Status, Is.EqualTo(Outcome.Feasible));
            Assert.That(result.Starts[1], Is.EqualTo(long.MaxValue));
        }

        [TestCase(null, Outcome.Unknown)]
        [TestCase(9, Outcome.Unknown)]
        [TestCase(0, Outcome.Incompatible)]
        [TestCase(2, Outcome.Incompatible)]
        public void CargoGatePrecedesRouteValidation(int? flags, Outcome expected)
        {
            var result = Plan((CargoFit.Feature?)flags, -1, null);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Starts, Is.Empty);
        }

        [TestCase(null, 0, 0, 0, 0)]
        [TestCase("", 0, 0, 0, 0)]
        [TestCase(" ", 0, 0, 0, 0)]
        [TestCase("B", -1, 0, 0, 0)]
        [TestCase("B", 0, -1, 0, 0)]
        [TestCase("B", 0, 1, 0, 0)]
        [TestCase("B", 0, 0, 0, -1)]
        [TestCase("A", 0, 0, 0, 0)]
        [TestCase("B", long.MaxValue, 0, 0, 0)]
        [TestCase("B", 0, long.MaxValue, long.MaxValue, 1)]
        public void BadDataOverridesEarlierMiss(string id, long travel, long open, long close, long service)
        {
            var result = Plan(Pallets, 1, new[] {
                new Stop("A", 0, 0, 0, 0), new Stop(id, travel, open, close, service)
            });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(result.Starts, Is.Empty);
            Assert.That(result.FirstLateId, Is.Null);
        }

        [Test]
        public void RequiresRouteAndNonnegativeStart()
        {
            Assert.That(Plan(Pallets, 0, null).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Plan(Pallets, 0, new Stop[0]).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Plan(Pallets, -1, new[] { new Stop("A", 0, 0, 0, 0) }).Status,
                Is.EqualTo(Outcome.InvalidData));
        }
    }
}
