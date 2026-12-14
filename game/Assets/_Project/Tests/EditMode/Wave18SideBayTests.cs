using System;
using Game.Gameplay;
using NUnit.Framework;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;
using Side = Game.Gameplay.SideBay.Side;

namespace Game.Tests.EditMode
{
    public class Wave18SideBayTests
    {
        // Fictional Grajewo customer. WORKING_VALUE poses and dimensions (m, rad).
        // Wiórowa geometry and HGV access UNVERIFIED.
        [TestCase(0)]
        [TestCase(0.6)]
        public void BoardPickupRequiresExposedMarkedSide(double yaw)
        {
            var bay = new Footprint(12, -7, yaw, 4, 16);
            var aligned = new Footprint(12, -7, yaw, 2.5, 13);
            var reversed = new Footprint(12, -7, yaw + Math.PI, 2.5, 13);

            Assert.IsTrue(DockEnvelope.Fits(bay, aligned, 0));
            Assert.IsFalse(DockEnvelope.Fits(bay, reversed, 0));
            Assert.IsTrue(SideBay.CanLoad(bay, Side.Right, aligned, Side.Right, true));
            Assert.IsFalse(SideBay.CanLoad(bay, Side.Right, reversed, Side.Right, true));
            Assert.IsTrue(SideBay.CanLoad(bay, Side.Left, reversed, Side.Right, true));
            Assert.IsFalse(SideBay.CanLoad(bay, Side.Right, aligned, Side.Left, true));
            Assert.IsFalse(SideBay.CanLoad(bay, Side.Right, aligned, Side.Right, false));
            Assert.IsTrue(SideBay.CanLoad(bay, Side.Right, aligned, Side.Right, true));
        }

        [TestCase(0.74, true)]
        [TestCase(0.76, false)]
        public void ReversedTrailerMustFitAcrossRotatedBay(double offset, bool expected)
        {
            const double yaw = 0.6;
            var bay = new Footprint(12, -7, yaw, 4, 16);
            var trailer = new Footprint(12 + offset * Math.Cos(yaw), -7 - offset * Math.Sin(yaw),
                yaw - Math.PI, 2.5, 13);
            Assert.AreEqual(expected, SideBay.CanLoad(bay, Side.Right, trailer, Side.Left, true));
        }

        [Test]
        public void PerpendicularSideCannotLoadEvenWithRoomToTurn()
        {
            var bay = new Footprint(0, 0, 0, 16, 16);
            var trailer = new Footprint(0, 0, Math.PI / 2, 2.5, 13);
            Assert.IsFalse(SideBay.CanLoad(bay, Side.Left, trailer, Side.Right, true));
            Assert.IsFalse(SideBay.CanLoad(bay, Side.Left, trailer, Side.Left, true));
        }
    }
}
