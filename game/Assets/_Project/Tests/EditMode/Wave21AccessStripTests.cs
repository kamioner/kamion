using System;
using Game.Gameplay;
using NUnit.Framework;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Tests
{
    public class Wave21AccessStripTests
    {
        // WORKING_VALUE: synthetic yard, metres and radians. Recessed fence at z = -9.
        static Footprint Place(double turn, double x, double z, double yaw, double width, double length)
        {
            double c = Math.Cos(turn), s = Math.Sin(turn);
            return new Footprint(c * x + s * z, c * z - s * x, turn + yaw, width, length);
        }

        [TestCase(0.0)]
        [TestCase(0.73)]
        public void TractorCrossesDrivewayWithoutAnyCornerInside(double turn)
        {
            var tractor = Place(turn, 0, 5, 0, 2, 6);
            var crossing = Place(turn, 0, 5, Math.PI / 2, 2, 10);
            var moved = Place(turn, 0, 0, Math.PI / 2, 2, 10);
            Assert.IsTrue(TruckBayFit.Fits(18, 8, 6, 2, 1));
            Assert.IsFalse(AccessStrip.CanPark(18, 8, 6, 2, 1, crossing, tractor));
            Assert.IsTrue(AccessStrip.CanPark(18, 8, 6, 2, 1, moved, tractor));
        }

        [TestCase(0.0)]
        [TestCase(0.73)]
        public void OnlyAngledTrailerBlocksGateAtRecessedFence(double turn)
        {
            var tractor = Place(turn, 0, 5, 0, 2, 6);
            var trailer = Place(turn, -2, -2, Math.PI / 6, 2, 10);
            var gate = Place(turn, -4.5, -5, 0, 2, 8);
            var moved = Place(turn, -6.5, -5, 0, 2, 8);
            Assert.IsTrue(TruckBayFit.Fits(18, 8, 16, 2, 1));
            Assert.IsTrue(AccessStrip.CanPark(18, 8, 6, 2, 1, gate, tractor));
            Assert.IsFalse(AccessStrip.CanPark(18, 8, 16, 2, 1, gate, tractor, trailer));
            Assert.IsTrue(AccessStrip.CanPark(18, 8, 16, 2, 1, moved, tractor, trailer));
            Assert.IsFalse(AccessStrip.CanPark(16, 8, 16, 2, 1, moved, tractor, trailer));
        }

        [Test]
        public void ContactAndInvalidFootprintsBlockParking()
        {
            var tractor = Place(0.73, 0, 5, 0, 2, 6);
            var tangent = Place(0.73, 2, 5, 0, 2, 8);
            var clear = Place(0.73, 3, 5, 0, 2, 8);
            Assert.IsFalse(AccessStrip.CanPark(18, 8, 6, 2, 1, tangent, tractor));
            Assert.IsFalse(AccessStrip.CanPark(18, 8, 6, 2, 1, default, tractor));
            Assert.IsFalse(AccessStrip.CanPark(18, 8, 16, 2, 1, clear, tractor, default(Footprint)));
        }
    }
}
