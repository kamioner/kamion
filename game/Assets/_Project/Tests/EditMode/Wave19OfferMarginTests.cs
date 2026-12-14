using System;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class Wave19OfferMarginTests
    {
        // WORKING_VALUE: all distances, consumption, balances, payments and prices are synthetic.
        [Test]
        public void EmptyApproachReversesRankingWithoutBookingFuel()
        {
            // Construct the internal snapshot in memory without opening a profile file.
            var profile = (DeliveryLedger.Snapshot)Activator.CreateInstance(typeof(DeliveryLedger.Snapshot),
                BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { 800m }, null);
            decimal before = profile.Balance;
            var direct = OfferMargin.Calculate(500m, 100, 0, 25, 6m);
            var alternative = OfferMargin.Calculate(450m, 100, 0, 25, 6m);
            var approach = OfferMargin.Calculate(500m, 100, 60, 25, 6m);

            Assert.That(direct.ResultPln, Is.EqualTo(350m));
            Assert.That(alternative.ResultPln, Is.EqualTo(300m));
            Assert.That(approach.FuelCostPln, Is.EqualTo(240m));
            Assert.That(approach.ResultPln, Is.EqualTo(260m));
            Assert.That(direct.ResultPln, Is.GreaterThan(alternative.ResultPln));
            Assert.That(approach.ResultPln, Is.LessThan(alternative.ResultPln));
            Assert.That(profile.Balance, Is.EqualTo(before));
            Assert.That(profile.Deliveries, Is.Empty);
            TestContext.WriteLine($"PLN: A {direct.ResultPln} -> {approach.ResultPln}, B {alternative.ResultPln}, balance {before} -> {profile.Balance}");
        }

        [Test]
        public void ChangingPricePreservesFractionalGroszAndLoss()
        {
            var a = OfferMargin.Calculate(1m, 0, 1, 25, 6.51m);
            var b = OfferMargin.Calculate(1m, 0, 1, 25, 7.23m);
            Assert.That(a.HasEstimate, Is.True);
            Assert.That(a.FuelCostPln, Is.EqualTo(1.6275m));
            Assert.That(b.ResultPln, Is.EqualTo(-0.8075m));
            Assert.That(OfferMargin.Calculate(1m, 0, 0, 25, 6m).ResultPln, Is.EqualTo(1m));
        }

        [TestCase(100, 0, null)]
        [TestCase(100, 0, 0d)]
        [TestCase(100, 0, -1d)]
        [TestCase(100, 0, double.NaN)]
        [TestCase(100, 0, double.PositiveInfinity)]
        [TestCase(-1, 10, 25d)]
        [TestCase(100, -1, 25d)]
        [TestCase(double.NaN, 0, 25d)]
        [TestCase(100, double.PositiveInfinity, 25d)]
        [TestCase(1e40, 0, 25d)]
        public void MissingOrInvalidInputKeepsOnlyPayment(double loaded, double empty, double? consumption)
        {
            AssertUnavailable(OfferMargin.Calculate(500m, loaded, empty, consumption, 6m));
        }

        [Test]
        public void MissingPriceDisablesRanking()
        {
            AssertUnavailable(OfferMargin.Calculate(500m, 100, 0, 25, null));
        }

        static void AssertUnavailable(OfferMargin margin)
        {
            Assert.That(margin.PaymentPln, Is.EqualTo(500m));
            Assert.That(margin.HasEstimate, Is.False);
            Assert.That(margin.FuelCostPln, Is.Null);
            Assert.That(margin.ResultPln, Is.Null);
        }
    }
}
