using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B1410Tests
    {
        [Test]
        public void RequotesSameOrderWithoutChangingInput()
        {
            var input = (capacity: 60d, before: 30d, after: 50d, request: 20d, price: 5m);
            var snapshot = input;
            var result = FuelOrderRevision.Calculate(input.capacity, input.before, input.after,
                input.request, input.price);
            Assert.That(result, Is.EqualTo((-10d, -50m, true)));
            Assert.That(input, Is.EqualTo(snapshot));
        }

        [Test]
        public void FullTankAndEqualVolumesKeepBeforeAfterOrder()
        {
            Assert.That(FuelOrderRevision.Calculate(60, 30, 60, 20, 5m), Is.EqualTo((-20d, -100m, true)));
            Assert.That(FuelOrderRevision.Calculate(60, 60, 60, 20, 5m), Is.EqualTo((0d, 0m, false)));
            Assert.That(FuelOrderRevision.Calculate(60, 30, 40, 20, 5m), Is.EqualTo((0d, 0m, false)));
        }

        [Test]
        public void PreservesFractionalCostsAndDistinguishesZeroFromMissing()
        {
            Assert.That(FuelOrderRevision.Calculate(60, 60, 59.875, 20, 5.123m), Is.EqualTo((0.125d, 0.640375m, true)));
            Assert.That(FuelOrderRevision.Calculate(60, 50, 30, 20, 0m), Is.EqualTo((10d, 0m, true)));
            Assert.That(FuelOrderRevision.Calculate(60, 30, 50, 0, 5m), Is.EqualTo((0d, 0m, false)));
            Assert.That(FuelOrderRevision.Calculate(60, 30, 60, 20, null), Is.Null);
        }

        [Test]
        public void RejectsInvalidVolumesLevelsAndPrice()
        {
            foreach (double bad in new[] { -1d, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => FuelOrderRevision.Calculate(bad, 0, 0, 20, 5m));
                Assert.Throws<ArgumentOutOfRangeException>(() => FuelOrderRevision.Calculate(60, bad, 0, 20, 5m));
                Assert.Throws<ArgumentOutOfRangeException>(() => FuelOrderRevision.Calculate(60, 0, bad, 20, 5m));
                Assert.Throws<ArgumentOutOfRangeException>(() => FuelOrderRevision.Calculate(60, 0, 0, bad, 5m));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelOrderRevision.Calculate(60, 61, 0, 20, 5m));
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelOrderRevision.Calculate(60, 0, 61, 20, 5m));
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelOrderRevision.Calculate(60, 0, 0, 20, -1m));
        }
    }
}
