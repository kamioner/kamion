using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Tests.EditMode
{
    public class B1501Tests
    {
        // WORKING_VALUE: synthetic metres and radians.
        static readonly F Dock = new F(2, 3, 0, 4, 8);
        const double Quarter = Math.PI / 2;

        static void Check(F dock, F trailer, bool fits, bool direction,
            double left, double right, double front, double rear)
        {
            const double tolerance = 0.25, epsilon = 1e-12;
            Assert.IsTrue(DockEdgeClearance.TryMeasure(dock, trailer, tolerance, out var m));
            Assert.AreEqual(DockEnvelope.Fits(dock, trailer, tolerance), m.Fits);
            Assert.AreEqual(fits, m.Fits);
            Assert.AreEqual(direction, m.DirectionMatches);
            Assert.AreEqual(left, m.Left, epsilon);
            Assert.AreEqual(right, m.Right, epsilon);
            Assert.AreEqual(front, m.Front, epsilon);
            Assert.AreEqual(rear, m.Rear, epsilon);
        }

        [Test]
        public void OnlyLeftOverhangsBeforeAndAfterQuarterTurn()
        {
            Check(Dock, new F(0.5, 4, 0, 2, 4), false, true, -0.25, 2.75, 1.25, 3.25);
            Check(new F(3, -2, Quarter, 4, 8), new F(4, -0.5, Quarter, 2, 4),
                false, true, -0.25, 2.75, 1.25, 3.25);
        }

        [Test]
        public void TouchingExpandedEdgeFits() =>
            Check(Dock, new F(0.75, 4, 0, 2, 4), true, true, 0, 2.5, 1.25, 3.25);

        [Test]
        public void PerpendicularTrailerHasSpaceButWrongDirection() =>
            Check(Dock, new F(2, 3, Quarter, 2, 4), false, false, 0.25, 0.25, 3.25, 3.25);

        [Test]
        public void AngledCornerOutsideDespiteCentreInside() =>
            Check(Dock, new F(1, 3, Math.Atan2(3, 4), 2, 4), false, true, -0.75, 1.25, 2.05, 2.05);

        [Test]
        public void MissingInvalidOrOverflowingInputsFail()
        {
            Assert.IsFalse(DockEdgeClearance.TryMeasure(null, Dock, 0, out _));
            Assert.IsFalse(DockEdgeClearance.TryMeasure(Dock, null, 0, out _));
            Assert.IsFalse(DockEdgeClearance.TryMeasure(Dock, Dock, null, out _));
            Assert.IsFalse(DockEdgeClearance.TryMeasure(Dock, default(F), 0, out _));
            Assert.IsFalse(DockEdgeClearance.TryMeasure(Dock, Dock, -1, out _));
            Assert.IsFalse(DockEdgeClearance.TryMeasure(Dock, Dock, double.NaN, out _));
            Assert.IsFalse(DockEdgeClearance.TryMeasure(Dock,
                new F(double.PositiveInfinity, 0, 0, 1, 1), 0, out _));
            Assert.IsFalse(DockEdgeClearance.TryMeasure(new F(double.MaxValue, 0, 0, 1, 1),
                new F(-double.MaxValue, 0, 0, 1, 1), 0, out _));
        }
    }
}
