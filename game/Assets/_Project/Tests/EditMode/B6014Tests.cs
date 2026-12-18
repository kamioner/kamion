using System;
using Game.Gameplay;
using NUnit.Framework;
using Rack = Game.Gameplay.BilliardRackBackhaul;
using Stop = Game.Gameplay.BilliardRackBackhaul.Stop;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic routes, capacities and pickups.
    public sealed class B6014Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void AnotherClubCompletesStackAtLimit()
        {
            var route = new[] { new Stop("Z", 2), new Stop("A", 1) };
            var result = Rack.Evaluate(Pallets | CargoFit.Feature.Refrigeration, 3, 1, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(true, result.Feasible);
            Assert.AreEqual(null, result.FirstOverLimitId);
            Assert.AreEqual(1L, result.AfterStops[0].Places);
            Assert.AreEqual(1L, result.AfterStops[1].Places);
            Assert.AreEqual(3L, result.AfterStops[1].TotalRacks);
        }

        [Test]
        public void FirstExcessSurvivesLaterPickupsInInputOrder()
        {
            var route = new[] { new Stop("Z", 3), new Stop("B", 1), new Stop("A", 4) };
            var result = Rack.Evaluate(Pallets, 3, 1, route);
            Assert.AreEqual(false, result.Feasible);
            Assert.AreEqual("B", result.FirstOverLimitId);
            Assert.AreEqual(3, result.AfterStops.Count);
            Assert.AreEqual(2L, result.AfterStops[1].Places);
            Assert.AreEqual(3L, result.AfterStops[2].Places);
            Assert.AreEqual(8L, result.AfterStops[2].TotalRacks);
        }

        [Test]
        public void RepeatDoesNotChangeRoute()
        {
            var route = new[] { new Stop("z", 0), new Stop("Z", 1) };
            var first = Rack.Evaluate(Pallets, 2, 0, route);
            var second = Rack.Evaluate(Pallets, 2, 0, route);
            Assert.AreEqual(0L, first.AfterStops[0].Places);
            Assert.AreEqual("Z", first.FirstOverLimitId);
            Assert.AreEqual(first.FirstOverLimitId, second.FirstOverLimitId);
            Assert.AreEqual(first.AfterStops[0], second.AfterStops[0]);
            Assert.AreEqual(first.AfterStops[1], second.AfterStops[1]);
            Assert.AreEqual(new Stop("z", 0), route[0]);
            Assert.AreEqual(new Stop("Z", 1), route[1]);
        }

        [Test]
        public void BlockedCoursesSkipEvenValidation()
        {
            var unknown = Rack.Evaluate(null, 0, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(0, unknown.AfterStops.Count);
            Assert.AreEqual(false, unknown.Feasible);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Rack.Evaluate((CargoFit.Feature)8, 1, 0, null).Fit);
            var blocked = Rack.Evaluate(CargoFit.Feature.None, 1, 0, new[] { new Stop("A", 1) });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(0, blocked.AfterStops.Count);
            Assert.AreEqual(null, blocked.FirstOverLimitId);
            Assert.AreEqual(false, blocked.Feasible);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var a = new Stop("A", 1);
            Assert.Throws<ArgumentNullException>(() => Rack.Evaluate(Pallets, 1, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Rack.Evaluate(Pallets, 0, 1, new[] { a }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Rack.Evaluate(Pallets, 1, -1, new[] { a }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Rack.Evaluate(Pallets, 1, 1, new[] { new Stop("A", -1) }));
            Assert.Throws<ArgumentException>(() => Rack.Evaluate(Pallets, 1, 1, new[] { new Stop(" ", 0) }));
            Assert.Throws<ArgumentException>(() => Rack.Evaluate(Pallets, 1, 1, new[] { default(Stop) }));
            Assert.Throws<ArgumentException>(() => Rack.Evaluate(Pallets, 1, 1, new[] { a, a }));
        }

        [Test]
        public void RoundingAndOverflowAtLongBoundary()
        {
            var max = new Stop("A", long.MaxValue);
            var result = Rack.Evaluate(Pallets, 2, long.MaxValue, new[] { max });
            Assert.AreEqual(1L << 62, result.AfterStops[0].Places);
            Assert.Throws<OverflowException>(() => Rack.Evaluate(Pallets, 2, 1, new[] { max, new Stop("B", 1) }));
        }
    }
}
