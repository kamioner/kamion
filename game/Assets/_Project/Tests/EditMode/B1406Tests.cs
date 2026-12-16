using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic litres and PLN.
    public class B1406Tests
    {
        [Test]
        public void FullTank()
        {
            var r = FuelReserveTarget.Calculate(60, 60, 55, 10, 5m);
            Assert.That((r.AddedLitres, r.FinalLitres, r.CostPln, r.ShortfallLitres),
                Is.EqualTo((0d, 60d, (decimal?)0m, 5d)));
        }

        [Test]
        public void MissingPrice()
        {
            var r = FuelReserveTarget.Calculate(60, 20, 55, 10, null);
            Assert.That((r.AddedLitres, r.FinalLitres, r.CostPln, r.ShortfallLitres),
                Is.EqualTo((40d, 60d, (decimal?)null, 5d)));
        }

        [Test]
        public void EnoughFuel()
        {
            var r = FuelReserveTarget.Calculate(60, 20, 5, 10, 5m);
            Assert.That((r.AddedLitres, r.FinalLitres, r.CostPln, r.ShortfallLitres),
                Is.EqualTo((0d, 20d, (decimal?)0m, 0d)));
        }

        [Test]
        public void Fraction()
        {
            var r = FuelReserveTarget.Calculate(60, 20, 15.25, 5, 5.123m);
            Assert.That((r.AddedLitres, r.FinalLitres, r.CostPln, r.ShortfallLitres),
                Is.EqualTo((0.25d, 20.25d, (decimal?)1.28075m, 0d)));
        }

        [Test]
        public void ExactCapacity()
        {
            var r = FuelReserveTarget.Calculate(60, 20, 50, 10, 0m);
            Assert.That((r.AddedLitres, r.FinalLitres, r.CostPln, r.ShortfallLitres),
                Is.EqualTo((40d, 60d, (decimal?)0m, 0d)));
        }

        [Test]
        public void OverCapacity()
        {
            var r = FuelReserveTarget.Calculate(60, 20, 55, 10, 5m);
            Assert.That((r.AddedLitres, r.FinalLitres, r.CostPln, r.ShortfallLitres),
                Is.EqualTo((40d, 60d, (decimal?)200m, 5d)));
        }

        [Test]
        public void EqualCostsPreserveRouteOrderAndInput()
        {
            var routes = new[] { (58d, 10d), (55d, 10d), (59d, 10d) };
            var original = routes.Clone();
            var results = FuelReserveTarget.CalculateAll(60, 20, routes, 5m);
            Assert.That(Array.ConvertAll(results, r => r.ShortfallLitres), Is.EqualTo(new[] { 8d, 5d, 9d }));
            Assert.That(routes, Is.EqualTo(original));
        }

        [Test]
        public void InvalidInputsAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelReserveTarget.Calculate(61, 61, 0, 0, -1m));
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelReserveTarget.Calculate(60, 61, 0, 0, 5m));
            foreach (double bad in new[] { -1d, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => FuelReserveTarget.Calculate(bad, 20, 55, 10, 5m));
                Assert.Throws<ArgumentOutOfRangeException>(() => FuelReserveTarget.Calculate(60, bad, 55, 10, 5m));
                Assert.Throws<ArgumentOutOfRangeException>(() => FuelReserveTarget.Calculate(60, 20, bad, 10, 5m));
                Assert.Throws<ArgumentOutOfRangeException>(() => FuelReserveTarget.Calculate(60, 20, 55, bad, 5m));
            }
            Assert.Throws<OverflowException>(() =>
                FuelReserveTarget.Calculate(60, 20, double.MaxValue, double.MaxValue, null));
        }
    }
}
