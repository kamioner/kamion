using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PotatoSeedOrder;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic field, varieties and stock.
    public sealed class B3902Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(10000, 40, Outcome.Ready)]
        [TestCase(10001, 41, Outcome.InsufficientStock)]
        [TestCase(1, 1, Outcome.Ready)]
        public void RoundsOnceAndUsesOnlyExactVariety(int area, int required, Outcome status)
        {
            var stock = new[] { new Stock("a", 100), new Stock("A", 40) };
            var result = Check(Pallets | CargoFit.Feature.Refrigeration, "A", area, 1000, 25, stock);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(required, result.RequiredBags);
            Assert.AreEqual(40, result.AvailableBags);
            Assert.AreEqual("a", stock[0].VarietyId);
            Assert.AreEqual(40, stock[1].Bags);
        }

        [Test]
        public void MissingVarietyIsShortage()
        {
            var result = Check(Pallets, "A", 10000, 1000, 25, new[] { new Stock("B", 50) });
            Assert.AreEqual(Outcome.InsufficientStock, result.Status);
            Assert.AreEqual(0, result.AvailableBags);
            Assert.AreEqual(40, result.RequiredBags);
        }

        [Test]
        public void ProductsUseLongBeforeMultiplication()
        {
            var stock = new[] { new Stock("A", long.MaxValue) };
            var result = Check(Pallets, "A", int.MaxValue, int.MaxValue, 1, stock);
            Assert.AreEqual(461168601413243L, result.RequiredBags);
            Assert.AreEqual(Outcome.Ready, result.Status);
            Assert.AreEqual(214749, Check(Pallets, "A", int.MaxValue, int.MaxValue, int.MaxValue, stock).RequiredBags);
        }

        [TestCase(null, Outcome.Unknown)]
        [TestCase(CargoFit.Feature.None, Outcome.Incompatible)]
        public void CargoStopsBeforeValidation(CargoFit.Feature? declared, Outcome expected)
        {
            var result = Check(declared, null, 0, 0, 0, null);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(0, result.RequiredBags);
            Assert.AreEqual(0, result.AvailableBags);
        }

        [TestCase(" ", 1, 1, 1)]
        [TestCase("A", 0, 1, 1)]
        [TestCase("A", 1, -1, 1)]
        [TestCase("A", 1, 1, 0)]
        public void RejectsInvalidOrder(string id, int area, int rate, int bag)
        {
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, id, area, rate, bag, new Stock[0]).Status);
        }

        [Test]
        public void ValidatesEntireStockEvenAfterMatch()
        {
            var match = new Stock("A", 1);
            Outcome Evaluate(params Stock[] stock) => Check(Pallets, "A", 1, 1, 1, stock).Status;
            Assert.AreEqual(Outcome.InvalidData, Evaluate(null));
            Assert.AreEqual(Outcome.InvalidData, Evaluate(match, new Stock("", 0)));
            Assert.AreEqual(Outcome.InvalidData, Evaluate(match, new Stock("B", -1)));
            Assert.AreEqual(Outcome.InvalidData, Evaluate(match, match));
        }
    }
}
