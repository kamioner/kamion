using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic litres and PLN per litre.
    public class B1407Tests
    {
        private const decimal Price = 6.12345m;

        [Test]
        public void IncludesReserveBoundaryWithoutChangingInput()
        {
            var used = new double[] { 10, 25, 26 };
            var before = (double[])used.Clone();
            var stop = FuelLastSafeStop.Calculate(50, 30, 5, used, Price).Value;
            Assert.That(stop.StationIndex, Is.EqualTo(1));
            Assert.That(stop.ArrivalLitres, Is.EqualTo(5d));
            Assert.That(stop.AddedLitres, Is.EqualTo(45d));
            Assert.That(stop.CostPln, Is.EqualTo(275.55525m));
            Assert.That(used, Is.EqualTo(before));
        }

        [Test]
        public void FirstTieRetainsVolumeWithoutPrice()
        {
            var stop = FuelLastSafeStop.Calculate(50, 30, 5, new double[] { 25, 25 }, null).Value;
            Assert.That(stop.StationIndex, Is.Zero);
            Assert.That(stop.ArrivalLitres, Is.EqualTo(5d));
            Assert.That(stop.AddedLitres, Is.EqualTo(45d));
            Assert.That(stop.CostPln, Is.Null);
        }

        [Test]
        public void FullTankNeedsOnlyFuelConsumedOnTheWay()
        {
            var full = FuelLastSafeStop.Calculate(50, 50, 5, new[] { 0d }, Price).Value;
            Assert.That(full.StationIndex, Is.Zero);
            Assert.That(full.ArrivalLitres, Is.EqualTo(50d));
            Assert.That(full.AddedLitres, Is.Zero);
            Assert.That(full.CostPln, Is.EqualTo(0m));
            var part = FuelLastSafeStop.Calculate(50, 50, 0, new[] { 0.25 }, Price).Value;
            Assert.That(part.CostPln, Is.EqualTo(1.5308625m));
        }

        [Test]
        public void NoSafeStationReturnsNull()
        {
            Assert.That(FuelLastSafeStop.Calculate(50, 30, 5, Array.Empty<double>(), Price), Is.Null);
            Assert.That(FuelLastSafeStop.Calculate(50, 30, 5, new[] { 26d }, Price), Is.Null);
        }

        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void RejectsInvalidVolumesEvenBeyondReach(double bad)
        {
            var used = new double[] { 10, 25, 26 };
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelLastSafeStop.Calculate(bad, 0, 0, used, Price));
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelLastSafeStop.Calculate(50, bad, 0, used, Price));
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelLastSafeStop.Calculate(50, 30, bad, used, Price));
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelLastSafeStop.Calculate(50, 30, 5, new[] { 26d, bad }, Price));
        }

        [Test]
        public void RejectsOverfillNegativePriceAndInvalidRoute()
        {
            var used = new double[] { 10, 25, 26 };
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelLastSafeStop.Calculate(50, 51, 5, used, Price));
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelLastSafeStop.Calculate(50, 30, 5, used, -1m));
            Assert.Throws<ArgumentException>(() => FuelLastSafeStop.Calculate(50, 30, 5, new[] { 25d, 10d }, Price));
            Assert.Throws<ArgumentNullException>(() => FuelLastSafeStop.Calculate(50, 30, 5, null, Price));
        }
    }
}
