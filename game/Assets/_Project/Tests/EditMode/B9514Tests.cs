using Game.Gameplay;
using NUnit.Framework;
using Freight = Game.Gameplay.PotteryRunFreight;

namespace Game.Tests.EditMode
{
    public sealed class B9514Tests
    {
        // WORKING_VALUE: sample masses and prices throughout this fixture.
        private static readonly Freight.Tariff Rate = new Freight.Tariff(500, 1000, 120, 70);

        [TestCase(2100, 1001, 1030)]
        [TestCase(1, 1, 670)]
        [TestCase(1000, 1000, 670)]
        [TestCase(1001, 0, 740)]
        [TestCase(0, 1000, 620)]
        [TestCase(0, 0, 500)]
        public void ChargesEachLegSeparately(long outbound, long back, long expected)
        {
            var result = Freight.Calculate(CargoFit.Feature.Pallets, outbound, back, Rate);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(expected, result.AmountGrosze);
        }

        [Test]
        public void DiscountCannotMakePriceNegative()
        {
            var rate = new Freight.Tariff(1, 100, 2, 6);
            Assert.AreEqual(0L, Freight.Calculate(CargoFit.Feature.Pallets, 1, 1, rate).AmountGrosze);
        }

        [Test]
        public void ChecksPalletsBeforePricing()
        {
            var unknown = Freight.Calculate(null, 1, 1, Rate);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.AmountGrosze);
            var missing = Freight.Calculate(CargoFit.Feature.Refrigeration, 1, 1, Rate);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Verdict);
            Assert.IsNull(missing.AmountGrosze);
            var undefined = Freight.Calculate((CargoFit.Feature)8, -1, 0, default);
            Assert.AreEqual(CargoFit.Verdict.Unknown, undefined.Verdict);
            Assert.IsNull(undefined.AmountGrosze);
        }

        [TestCase(-1, 0, 1, 1, 1, 0)]
        [TestCase(0, -1, 1, 1, 1, 0)]
        [TestCase(0, 0, -1, 1, 1, 0)]
        [TestCase(1, 1, 1, 0, 1, 0)]
        [TestCase(1, 1, 1, -1, 1, 0)]
        [TestCase(1, 1, 1, 1, -1, 0)]
        [TestCase(1, 1, 1, 1, 1, -1)]
        [TestCase(1, 0, long.MaxValue, 1, 1, 0)]
        [TestCase(long.MaxValue, long.MaxValue, 0, 1, long.MaxValue, 0)]
        public void InvalidDataHasNoPriceDespiteFit(long outbound, long back, long fee,
            long unit, long price, long discount)
        {
            var rate = new Freight.Tariff(fee, unit, price, discount);
            var result = Freight.Calculate(CargoFit.Feature.Pallets, outbound, back, rate);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.IsNull(result.AmountGrosze);
        }

        [Test]
        public void DiscountCanBringTotalBackIntoRange()
        {
            var rate = new Freight.Tariff(0, 1, 1, long.MaxValue);
            var result = Freight.Calculate(CargoFit.Feature.Pallets, long.MaxValue, long.MaxValue, rate);
            Assert.AreEqual(long.MaxValue, result.AmountGrosze);
        }

        [Test]
        public void RepeatLeavesTariffIntact()
        {
            var rate = Rate;
            var declared = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
            var first = Freight.Calculate(declared, 2100, 1001, rate);
            Assert.AreEqual(1030L, first.AmountGrosze);
            Assert.AreEqual(first, Freight.Calculate(declared, 2100, 1001, rate));
            Assert.AreEqual(Rate, rate);
        }
    }
}
