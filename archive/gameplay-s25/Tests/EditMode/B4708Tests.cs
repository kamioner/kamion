using System;
using Game.Gameplay;
using NUnit.Framework;
using Eta = Game.Gameplay.KayakRiverEta;
using Point = Game.Gameplay.KayakRiverEta.Point;

namespace Game.Tests
{
    // WORKING_VALUE, continuous simulation minutes.
    public sealed class B4708Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Point[] Route() => new[]
        {
            new Point("Z", 0, 0, 9),
            new Point("B", 50, 70, 20),
            new Point("b", 10, 15, 5),
            new Point("A", 8, 12, 3),
            new Point("M", 4, 6, 30)
        };

        [TestCase("Z", 1530, 1561)]
        [TestCase("B", 1460, 1471)]
        [TestCase("A", 1434, 1436)]
        [TestCase("M", 1430, 1430)]
        public void RemainingRoute(string id, long early, long late)
        {
            var route = Route();
            var original = (Point[])route.Clone();
            var result = Eta.Estimate(Pallets | CargoFit.Feature.Refrigeration, route, id, 1430);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(early, result.Plan.Value.EarliestMinute);
            Assert.AreEqual(late, result.Plan.Value.LatestMinute);
            CollectionAssert.AreEqual(original, route);
        }

        [Test]
        public void CargoGatePrecedesRouteAccess()
        {
            var unknown = Eta.Estimate(null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsFalse(unknown.Plan.HasValue);
            var rejected = Eta.Estimate(CargoFit.Feature.None, Route(), "Z", 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsFalse(rejected.Plan.HasValue);
        }

        [Test]
        public void InvalidRouteOrReport()
        {
            Assert.Throws<ArgumentNullException>(() => Eta.Estimate(Pallets, null, "M", 0));
            Assert.Throws<ArgumentException>(() => Eta.Estimate(Pallets, Array.Empty<Point>(), "M", 0));
            Assert.Throws<ArgumentException>(() => Eta.Estimate(Pallets, Route(), " ", 0));
            Assert.Throws<ArgumentException>(() => Eta.Estimate(Pallets, Route(), "m", 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Eta.Estimate(Pallets, Route(), "M", -1));
            var route = Route();
            route[1] = default;
            Assert.Throws<ArgumentException>(() => Eta.Estimate(Pallets, route, "M", 0));
            route[1] = route[2];
            Assert.Throws<ArgumentException>(() => Eta.Estimate(Pallets, route, "M", 0));
        }

        [TestCase(0, 0, 1, 0)]
        [TestCase(1, -1, 1, 0)]
        [TestCase(2, 2, 1, 0)]
        [TestCase(3, 0, 0, -1)]
        public void InvalidTimeEvenBeforeReport(int index, long min, long max, long stop)
        {
            var route = Route();
            route[index] = new Point("X", min, max, stop);
            Assert.Throws<ArgumentOutOfRangeException>(() => Eta.Estimate(Pallets, route, "M", 0));
        }

        [Test]
        public void ExactLimitAndOverflow()
        {
            var result = Eta.Estimate(Pallets, Route(), "A", long.MaxValue - 6);
            Assert.AreEqual(long.MaxValue, result.Plan.Value.LatestMinute);
            Assert.Throws<OverflowException>(() => Eta.Estimate(Pallets, Route(), "A", long.MaxValue - 5));
            var route = Route();
            route[3] = new Point("A", 0, long.MaxValue, 1);
            Assert.Throws<OverflowException>(() => Eta.Estimate(Pallets, route, "b", 0));
        }
    }
}
