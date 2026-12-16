using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1207Tests
    {
        // WORKING_VALUE: 100 km, 1 PLN/L, rates in L/100 km.
        [TestCase(0)]
        [TestCase(100)]
        public void AlternativesUseSameBalanceBeforePayment(int payment)
        {
            var offers = new[]
            {
                OfferMargin.Calculate(payment, 100, 0, 8, 1m),
                OfferMargin.Calculate(payment, 100, 0, 11, 1m),
                OfferMargin.Calculate(payment, 100, 0, null, 1m)
            };

            Assert.That(OfferCashReserve.ShortfallsPln(offers, 8m),
                Is.EqualTo(new decimal?[] { 0m, 3m, null }));
            Assert.That(OfferCashReserve.ShortfallsPln(offers, 10.99m),
                Is.EqualTo(new decimal?[] { 0m, 0.01m, null }));
        }
    }
}
