using System;
using Game.Gameplay;
using NUnit.Framework;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Tests.EditMode
{
    public class S24StraightExitTests
    {
        // Augustów A, fictional fittings delivery. All cargo, poses and dimensions
        // WORKING_VALUE (m, rad). Real address, gate and access UNVERIFIED.
        const double FrontToGate = 8;

        [TestCase(0.0)]
        [TestCase(0.73)]
        [TestCase(-1.9)]
        public void FittingsDeliveryNeedsFullWidthBeyondDock(double yaw)
        {
            Footprint Place(double x, double z, double width, double length) =>
                new Footprint(30 + x * Math.Cos(yaw) + z * Math.Sin(yaw),
                    -20 - x * Math.Sin(yaw) + z * Math.Cos(yaw), yaw, width, length);

            var dock = Place(0, 0, 4, 14);
            var rig = Place(0, 0, 3, 12);
            var crate = Place(1.8, 10, 1, 1);
            var beyondGate = Place(0, 15, 1, 1);
            Assert.That(DockEnvelope.Fits(dock, rig, 0), Is.True);
            Assert.That(StraightExit.IsClear(rig, FrontToGate, new[] { beyondGate, crate }), Is.False);
            Assert.That(StraightExit.IsClear(rig, FrontToGate, new[] { beyondGate }), Is.True);
            Assert.That(StraightExit.IsClear(rig, FrontToGate, new[] { Place(2, 10, 1, 1) }), Is.False);
        }

        [TestCase(0, 5.49, true)]
        [TestCase(0, 5.5, false)]
        [TestCase(0, 14.5, false)]
        [TestCase(0, 14.51, true)]
        [TestCase(-2, 10, false)]
        [TestCase(-2.01, 10, true)]
        public void OnlyContactOrOverlapBlocks(double x, double z, bool expected)
        {
            var rig = new Footprint(0, 0, 0, 3, 12);
            var crate = new Footprint(x, z, 0, 1, 1);
            bool clear = StraightExit.IsClear(rig, FrontToGate, new[] { crate });
            TestContext.WriteLine($"WORKING_VALUE lane X=[-1.5,1.5] Z=[6,14] crate=1x1 X={x} Z={z} clear={clear}");
            Assert.That(clear, Is.EqualTo(expected));
        }

        [TestCase(2.5, true)]
        [TestCase(1.6, false)]
        public void DiagonalObstacleNearGateCorner(double x, bool expected)
        {
            var rig = new Footprint(0, 0, 0, 3, 12);
            var beam = new Footprint(x, 14.1, -Math.PI / 4, 0.4, 4);
            Assert.That(StraightExit.IsClear(rig, FrontToGate, new[] { beam }), Is.EqualTo(expected));
        }
    }
}
