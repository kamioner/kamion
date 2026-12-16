using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic litres and PLN per litre.
    public class B1409Tests
    {
        [TestCase(42, 3, 0, true)]
        [TestCase(45, 0, 0, true)]
        [TestCase(46, 0, 1, false)]
        public void UsesActualFillAndProtectsReserve(double route, double detour, double deficit, bool covered)
        {
            var result = FuelDetourLimit.Calculate(50, 40, 20, route, 5, 6.12345m);
            Assert.That(result.Volume, Is.EqualTo((10d, 50d)));
            Assert.That(result.CostPln, Is.EqualTo(61.2345m));
            Assert.That(result.DetourLitres, Is.EqualTo(detour));
            Assert.That(result.DeficitLitres, Is.EqualTo(deficit));
            Assert.That(result.BasePlanCovered, Is.EqualTo(covered));
        }

        [Test]
        public void FullTankWithoutPriceStillHasALimit()
        {
            var result = FuelDetourLimit.Calculate(50, 50, 20, 42, 5, null);
            Assert.That(result.Volume, Is.EqualTo((0d, 50d)));
            Assert.That(result.CostPln, Is.Null);
            Assert.That(result.DetourLitres, Is.EqualTo(3d));
        }

        [Test]
        public void EqualLimitsKeepInputOrderAndExactCosts()
        {
            var requests = new[] { 0.25, 0.5 };
            var snapshot = (double[])requests.Clone();
            var results = Array.ConvertAll(requests, x => FuelDetourLimit.Calculate(50, 40, x, x, 5, 6.12345m));
            Assert.That(requests, Is.EqualTo(snapshot));
            Assert.That(results[0].DetourLitres, Is.EqualTo(35d));
            Assert.That(results[1].DetourLitres, Is.EqualTo(35d));
            Assert.That(results[0].CostPln, Is.EqualTo(1.5308625m));
            Assert.That(results[1].CostPln, Is.EqualTo(3.061725m));
        }

        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void RejectsInvalidVolumesEvenWithoutPrice(double x)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelDetourLimit.Calculate(x, 0, 0, 0, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelDetourLimit.Calculate(50, x, 0, 0, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelDetourLimit.Calculate(50, 0, x, 0, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelDetourLimit.Calculate(50, 0, 0, x, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelDetourLimit.Calculate(50, 0, 0, 0, x, null));
        }

        [Test]
        public void RejectsOverfillAndNegativePrice()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelDetourLimit.Calculate(50, 51, 0, 0, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelDetourLimit.Calculate(50, 40, 0, 0, 0, -1m));
        }
    }
}
