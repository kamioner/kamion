using Game.Core.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    public class B1018Tests
    {
        // WORKING_VALUE: synthetic positions [m], speed limits [km/h] and times [s].
        static RoutePath Route()
        {
            var route = new RoutePath(3, 2);
            route.Add(Vector2.zero, 0, 36);
            route.Add(new Vector2(100, 0), 0, 18);
            route.Add(new Vector2(200, 0), 0, 0);
            return route;
        }

        [TestCase(50, 100, 60, 15, 60)]
        [TestCase(50, 50, 60, 15, 60)]
        [TestCase(50, 150, 60, 15, 0)]
        [TestCase(105, 100, 60, 9, 0)]
        [TestCase(50, 160, 60, 15, 0)]
        [TestCase(150, 150, 60, 0, 0)]
        [TestCase(50, 100, 0, 15, 0)]
        public void OnlyStopsFromCurrentPositionUpToGateCount(float current, float stop,
            float duration, float drive, float saved)
        {
            var eta = SkippedStopEta.Calculate(Route(), current, 150, stop, duration);
            Assert.IsTrue(eta.HasValue);
            Assert.AreEqual(drive, eta.Value.SkippedSeconds);
            Assert.AreEqual(saved, eta.Value.PlannedSeconds - eta.Value.SkippedSeconds);
        }

        [TestCase(50, 150, 100, -1)]
        [TestCase(150, 50, 100, 60)]
        [TestCase(50, 201, 100, 60)]
        [TestCase(50, 150, -1, 60)]
        [TestCase(50, 150, float.NaN, 60)]
        [TestCase(50, 150, 100, float.PositiveInfinity)]
        public void InvalidInputHasNoEta(float current, float gate, float stop, float duration)
        {
            Assert.IsNull(SkippedStopEta.Calculate(Route(), current, gate, stop, duration));
        }

        [Test]
        public void MissingRouteHasNoEta()
        {
            Assert.IsNull(SkippedStopEta.Calculate(null, 50, 150, 100, 60));
            Assert.IsNull(SkippedStopEta.Calculate(new RoutePath(2, 1), 50, 150, 100, 60));
        }
    }
}
