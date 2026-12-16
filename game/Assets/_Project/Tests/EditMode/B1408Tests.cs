using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic litres and PLN.
    public class B1408Tests
    {
        [Test]
        public void StopBeforeSecond()
        {
            var plan = new[] { (10d, 12d), (0d, 9d) };
            var original = plan.Clone();
            Assert.AreEqual(((int? Leg, double Fuel, double Missing, decimal? Cost))(2, 8d, 1d, 20m),
                FuelPlanReplay.Calculate(20, 15, 4m, plan));
            CollectionAssert.AreEqual((Array)original, plan);
        }

        [Test]
        public void FullTankExactRange()
        {
            Assert.AreEqual(((int? Leg, double Fuel, double Missing, decimal? Cost))(null, 0d, 0d, 0m),
                FuelPlanReplay.Calculate(20, 20, 4m, new[] { (10d, 20d) }));
        }

        [Test]
        public void EqualRequestsKeepOrder()
        {
            Assert.AreEqual(((int? Leg, double Fuel, double Missing, decimal? Cost))(1, 2d, 1d, 8m),
                FuelPlanReplay.Calculate(20, 0, 4m, new[] { (2d, 3d), (2d, 0d) }));
        }

        [Test]
        public void MissingPrice()
        {
            var plan = new[] { (10d, 12d), (0d, 9d) };
            var original = plan.Clone();
            Assert.AreEqual(((int? Leg, double Fuel, double Missing, decimal? Cost))(2, 8d, 1d, null),
                FuelPlanReplay.Calculate(20, 15, null, plan));
            CollectionAssert.AreEqual((Array)original, plan);
        }

        [Test]
        public void UnroundedTotal()
        {
            Assert.AreEqual(((int? Leg, double Fuel, double Missing, decimal? Cost))(null, 0.5, 0d, 0.92625m),
                FuelPlanReplay.Calculate(1, 0, 1.235m, new[] { (0.25, 0.25), (0.5, 0d) }));
        }

        [Test]
        public void Empty()
        {
            Assert.AreEqual(((int? Leg, double Fuel, double Missing, decimal? Cost))(null, 15d, 0d, null),
                FuelPlanReplay.Calculate(20, 15, null, Array.Empty<(double, double)>()));
        }

        [Test]
        public void RejectsInvalidInputsEvenAfterFailedLeg()
        {
            var plan = new[] { (10d, 12d), (0d, 9d) };
            foreach (double x in new[] { -1d, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => FuelPlanReplay.Calculate(x, 0, 4m, plan));
                Assert.Throws<ArgumentOutOfRangeException>(() => FuelPlanReplay.Calculate(20, x, 4m, plan));
                Assert.Throws<ArgumentOutOfRangeException>(() => FuelPlanReplay.Calculate(20, 15, 4m, new[] { (x, 1d) }));
                Assert.Throws<ArgumentOutOfRangeException>(() => FuelPlanReplay.Calculate(20, 15, 4m, new[] { (0d, 21d), (0d, x) }));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelPlanReplay.Calculate(20, 21, 4m, plan));
            Assert.Throws<ArgumentOutOfRangeException>(() => FuelPlanReplay.Calculate(20, 15, -1m, plan));
            Assert.Throws<ArgumentNullException>(() => FuelPlanReplay.Calculate(20, 15, 4m, null));
        }
    }
}
