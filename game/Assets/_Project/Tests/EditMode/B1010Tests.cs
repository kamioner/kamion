using Game.Core.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    public class B1010Tests
    {
        // WORKING_VALUE: A -> B -> A -> C, each edge 100 m.
        static RoutePath Loop()
        {
            var p = new RoutePath(4, 3);
            p.Add(Vector2.zero, 0, 36, 1);
            p.Add(new Vector2(100, 0), 0, 18, 1);
            p.Add(Vector2.zero, 0, 0, 1);
            p.Add(new Vector2(0, 100), 0, 0, 1);
            return p;
        }

        [Test]
        public void RepeatedPointUsesRouteOrder()
        {
            var p = Loop();
            Assert.AreEqual(p.Points[0], p.Points[2]);
            Assert.Greater(p.S[2], p.S[0]);
            Assert.That(NavEta.SecondsBetween(p, p.S[0], p.S[2]), Is.EqualTo(30f).Within(0.001f));
            Assert.IsNull(NavEta.SecondsBetween(p, p.S[2], p.S[0]));
            Assert.AreEqual(0f, NavEta.SecondsBetween(p, 150, 150));
        }

        [Test]
        public void PartialEdgesRespectLimitsAndSumToWhole()
        {
            var p = Loop();
            var middle = NavEta.SecondsBetween(p, 50, 250);
            Assert.That(middle, Is.EqualTo(28.6f).Within(0.001f));
            var total = NavEta.SecondsBetween(p, 0, 50) + middle + NavEta.SecondsBetween(p, 250, p.Length);
            Assert.That(total, Is.EqualTo(NavEta.RemainingSeconds(p, 0)).Within(0.001f));
            p.Limit[1] = 36;
            Assert.That(NavEta.SecondsBetween(p, 50, 250), Is.EqualTo(18.6f).Within(0.001f));
        }

        [Test]
        public void MissingRouteOrInvalidPositionHasNoTime()
        {
            Assert.IsNull(NavEta.SecondsBetween(null, 0, 0));
            Assert.IsNull(NavEta.SecondsBetween(new RoutePath(4, 3), 0, 0));
            Assert.IsNull(NavEta.SecondsBetween(Loop(), -1, 0));
            Assert.IsNull(NavEta.SecondsBetween(Loop(), 0, 301));
            Assert.AreEqual(0f, NavEta.RemainingSeconds(null, 0));
        }
    }
}
