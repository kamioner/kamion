using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1007Tests
    {
        // WORKING_VALUE: 80 loaded km + 20 empty km, 10 L/100 km, 5 PLN/L.
        [TestCase(4000, 1000)]
        [TestCase(4999, 1)]
        [TestCase(5000, 0)]
        [TestCase(5001, 0)]
        public void ShortfallCoversOnlyLoss(int paymentGrosz, int shortfallGrosz)
        {
            decimal payment = paymentGrosz / 100m;
            var margin = OfferMargin.Calculate(payment, 80, 20, 10, 5m);

            Assert.That(margin.FuelShortfallPln, Is.EqualTo(shortfallGrosz / 100m));
            Assert.That(margin.PaymentPln, Is.EqualTo(payment));
            Assert.That(margin.FuelCostPln, Is.EqualTo(50m));
            Assert.That(margin.ResultPln, Is.EqualTo(payment - 50m));
        }

        [Test]
        public void MissingPriceLeavesShortfallUnknown()
        {
            var margin = OfferMargin.Calculate(50m, 80, 20, 10, null);

            Assert.That(margin.FuelShortfallPln, Is.Null);
            Assert.That(margin.ResultPln, Is.Null);
            Assert.That(margin.PaymentPln, Is.EqualTo(50m));
        }
    }
}
