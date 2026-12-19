using System;
using NUnit.Framework;
using static Game.Gameplay.ReliefMapDetour;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    public class B8812Tests
    {
        // WORKING_VALUE, absolute simulation minutes.
        private Stop[] route;
        private (string, string, long)[] legs;
        private readonly Stop pickup = new Stop("P", 2, 19);

        [SetUp]
        public void SetUp()
        {
            route = new[] { new Stop("D", 0, 0), new Stop("A", 1, 100),
                new Stop("B", 1, 100), new Stop("D", 0, 24) };
            legs = new (string, string, long)[] {
                ("D","A",5), ("A","B",5), ("B","D",5),
                ("D","P",2), ("P","A",3), ("A","P",4),
                ("P","B",4), ("B","P",5), ("P","D",5) };
        }

        [Test]
        public void EarliestReturnAndTieBreak()
        {
            Assert.That(Find(Feature.Pallets, 0, route, pickup, legs),
                Is.EqualTo((Verdict.Compatible, Outcome.Success, 1, 19L)));
            legs[5] = ("A", "P", 1);
            Assert.That(Find(Feature.Pallets, 0, route, pickup, legs).Index, Is.EqualTo(1));
            legs[5] = ("A", "P", 0);
            Assert.That(Find(Feature.Pallets, 0, route, pickup, legs).Index, Is.EqualTo(2));
        }

        [Test]
        public void LaterDeliveryRulesOutShortestDetour()
        {
            route[2] = new Stop("B", 1, 12);
            var original = (Stop[])route.Clone();
            var drives = legs.Clone();
            var result = Find(Feature.Pallets, 0, route, pickup, legs);
            Assert.That(result, Is.EqualTo((Verdict.Compatible, Outcome.Success, 3, 24L)));
            Assert.That(Find(Feature.Pallets, 0, route, pickup, legs), Is.EqualTo(result));
            Assert.That(route, Is.EqualTo(original));
            Assert.That(legs, Is.EqualTo(drives));
        }

        [Test]
        public void PickupAndReturnDeadlinesIncludeService()
        {
            route[2] = new Stop("B", 1, 12);
            Assert.That(Find(Feature.Pallets, 0, route, new Stop("P", 2, 18), legs).Status,
                Is.EqualTo(Outcome.Infeasible));
            route[3] = new Stop("D", 0, 23);
            Assert.That(Find(Feature.Pallets, 0, route, pickup, legs).Status, Is.EqualTo(Outcome.Infeasible));
        }

        [Test]
        public void FitBeforeValidation()
        {
            Assert.That(Find(null, -1, null, default, null),
                Is.EqualTo((Verdict.Unknown, Outcome.Blocked, -1, -1L)));
            Assert.That(Find(Feature.None, -1, null, default, null),
                Is.EqualTo((Verdict.Incompatible, Outcome.Blocked, -1, -1L)));
        }

        [Test]
        public void InvalidIdOrOverflow()
        {
            Assert.That(Find(Feature.Pallets, 0, route, new Stop("A", 2, 19), legs).Status,
                Is.EqualTo(Outcome.Invalid));
            Assert.That(Find(Feature.Pallets, long.MaxValue, route, pickup, legs).Status,
                Is.EqualTo(Outcome.Invalid));
        }

        [Test]
        public void InvalidDirectedLegs()
        {
            legs[5] = ("A", "P", -1);
            Assert.That(Find(Feature.Pallets, 0, route, pickup, legs).Status, Is.EqualTo(Outcome.Invalid));
            legs[5] = ("A", "X", 4);
            Assert.That(Find(Feature.Pallets, 0, route, pickup, legs).Status, Is.EqualTo(Outcome.Invalid));
            legs[5] = legs[0];
            Assert.That(Find(Feature.Pallets, 0, route, pickup, legs).Status, Is.EqualTo(Outcome.Invalid));
            Array.Resize(ref legs, 5);
            Assert.That(Find(Feature.Pallets, 0, route, pickup, legs).Status, Is.EqualTo(Outcome.Invalid));
        }
    }
}
