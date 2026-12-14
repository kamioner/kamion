using System;
using Game.Gameplay;
using NUnit.Framework;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Tests.EditMode
{
    public class Wave15DockEnvelopeTests
    {
        // WORKING_VALUE: synthetic poses, dimensions and tolerances in metres and radians.
        const double Turn = Math.PI / 2;

        [TestCase(0, 0, true)]
        [TestCase(0, Math.PI, false)]
        [TestCase(0, Turn, false)]
        [TestCase(0, 2 * Math.PI, true)]
        public void SameSquareRequiresRearFacingDock(double x, double angle, bool expected)
        {
            var dock = new Footprint(x, 0, Turn, 4, 4);
            var trailer = new Footprint(x, 0, Turn + angle, 4, 4);
            Assert.AreEqual(expected, DockEnvelope.Fits(dock, trailer, 0));
        }

        [TestCase(0, 0, 0.5, true)]
        [TestCase(128, -64, 0.5, true)]
        [TestCase(0, 0, 0.501, false)]
        [TestCase(128, -64, 0.501, false)]
        public void TranslationPreservesSideBoundary(double x, double z, double offset, bool expected)
        {
            var dock = new Footprint(x, z, Turn, 3, 10);
            var trailer = new Footprint(x, z - offset, Turn, 2, 8);
            Assert.AreEqual(expected, DockEnvelope.Fits(dock, trailer, 0));
        }

        [TestCase(1.125, true)]
        [TestCase(-1.125, true)]
        [TestCase(1.126, false)]
        [TestCase(-1.126, false)]
        public void LongitudinalToleranceIsInclusive(double x, bool expected)
        {
            var dock = new Footprint(0, 0, Turn, 3, 10);
            var trailer = new Footprint(x, 0, Turn, 2, 8);
            Assert.AreEqual(expected, DockEnvelope.Fits(dock, trailer, 0.125));
        }

        [TestCase(1, 1)]
        [TestCase(1, -1)]
        [TestCase(-1, 1)]
        [TestCase(-1, -1)]
        public void OneProtrudingCornerRejectsWholeTrailer(int side, int end)
        {
            // sin(delta)=0.6, cos(delta)=0.8 in magnitude. Lateral extent = 0.8 + 1.2.
            var dock = new Footprint(0, 0, Turn, 4.2, 6);
            double yaw = Turn + side * end * Math.Atan2(3, 4);
            Assert.IsTrue(DockEnvelope.Fits(dock, new Footprint(0, 0, yaw, 2, 4), 0));
            Assert.IsFalse(DockEnvelope.Fits(dock, new Footprint(0, -side * 0.2, yaw, 2, 4), 0));
        }
    }
}
