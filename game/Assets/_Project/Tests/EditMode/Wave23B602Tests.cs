using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class Wave23B602Tests
    {
        // WORKING_VALUE: synthetic tank, price list and prices in thousandths of PLN.
        const string Version = "test-v23";

        [TestCase(null, FuelPriceKind.MissingPrice)]
        [TestCase(-1, FuelPriceKind.NegativePrice)]
        [TestCase(0, FuelPriceKind.Free)]
        [TestCase(6123, FuelPriceKind.Paid)]
        public void SameRequest(int? thousandths, FuelPriceKind expected)
        {
            decimal? price = thousandths / 1000m;
            var state = FuelPriceState.Classify(100, 98.75, 2, price, Version);
            Assert.AreEqual(expected, state.Kind);
            Assert.AreEqual(Version, state.PriceListVersion);
            if (expected == FuelPriceKind.MissingPrice || expected == FuelPriceKind.NegativePrice)
            {
                Assert.IsNull(state.Quote);
                return;
            }

            Assert.AreEqual(Version, state.Quote.PriceListVersion);
            Assert.AreEqual(1.25m, state.Quote.AddedLitres);
            Assert.AreEqual(expected == FuelPriceKind.Free ? 0m : 7.65375m, state.Quote.CostPln);
        }

        [TestCase(0)]
        [TestCase(6123)]
        public void FullTankIsNotAPortion(int thousandths)
        {
            var state = FuelPriceState.Classify(100, 100, 2, thousandths / 1000m, Version);
            Assert.AreEqual(FuelPriceKind.NoRoom, state.Kind);
            Assert.AreEqual(Version, state.PriceListVersion);
            Assert.AreEqual(0m, state.Quote.AddedLitres);
            Assert.AreEqual(0m, state.Quote.CostPln);
        }
    }
}
