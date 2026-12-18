using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CandleInsert;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample dimensions, times, prices and stock counts.
    public class B4801Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Insert Exact = new Insert("A", 48, 95, 720, 300, 1);

        [Test]
        public void ExactFitUsesEachTotalClearanceOnce()
        {
            var result = Select(Pallets | CargoFit.Feature.Refrigeration, 50, 100, 2, 5, new[]
            {
                new Insert("wide", 49, 95, 800, 1, 1),
                new Insert("high", 48, 96, 800, 1, 1),
                new Insert("empty", 48, 95, 800, 1, 0), Exact
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual(Exact, result.Choice);
        }

        [Test]
        public void LongerThenCheaperThenOrdinalWithoutChangingInput()
        {
            var items = new[]
            {
                new Insert("0", 40, 90, 719, 1, 1),
                new Insert("1", 40, 90, 720, 301, 1),
                new Insert("a", 40, 90, 720, 300, 1), Exact
            };
            var original = (Insert[])items.Clone();
            Assert.AreEqual(Exact, Select(Pallets, 50, 100, 2, 5, items).Choice);
            CollectionAssert.AreEqual(original, items);
            System.Array.Reverse(items);
            Assert.AreEqual(Exact, Select(Pallets, 50, 100, 2, 5, items).Choice);
        }

        [TestCase(0, 0, 0)]
        [TestCase(3, 5, 1)]
        [TestCase(2, 6, 1)]
        [TestCase(int.MaxValue, int.MaxValue, 1)]
        public void NoAvailableFit(int diameterGap, int heightGap, int stock)
        {
            var item = new Insert("X", 48, 95, 720, 300, stock);
            var result = Select(Pallets, 50, 100, diameterGap, heightGap, new[] { item });
            Assert.AreEqual(Outcome.NoMatch, result.Status);
            Assert.AreEqual(null, result.Choice);
        }

        [Test]
        public void EmptyCatalogAndMissingCatalogDiffer()
        {
            Assert.AreEqual(Outcome.NoMatch, Select(Pallets, 1, 1, 0, 0, new Insert[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 1, 1, 0, 0, null).Status);
        }

        [Test]
        public void ExtremeDimensionsDoNotWrap()
        {
            const int max = int.MaxValue;
            var item = new Insert("X", max, max, max, max, max);
            Assert.AreEqual(item, Select(Pallets, max, max, 0, 0, new[] { item }).Choice);
            Assert.AreEqual(Outcome.NoMatch, Select(Pallets, max, max, 1, 1, new[] { item }).Status);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void CargoCheckedBeforeValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Select(declared, 0, 0, 0, 0, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(null, result.Status);
            Assert.AreEqual(null, result.Choice);
        }

        [TestCase(0, 1, 0, 0)]
        [TestCase(1, -1, 0, 0)]
        [TestCase(1, 1, int.MinValue, 0)]
        [TestCase(1, 1, 0, -1)]
        public void InvalidLamp(int diameter, int height, int diameterGap, int heightGap)
        {
            var result = Select(Pallets, diameter, height, diameterGap, heightGap, new[] { Exact });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.Choice);
        }

        [TestCase(null, 1, 1, 1, 1, 1)]
        [TestCase("", 1, 1, 1, 1, 1)]
        [TestCase(" ", 1, 1, 1, 1, 1)]
        [TestCase("A", 1, 1, 1, 1, 0)]
        [TestCase("X", 0, 1, 1, 1, 1)]
        [TestCase("X", 1, 0, 1, 1, 1)]
        [TestCase("X", 1, 1, 0, 1, 1)]
        [TestCase("X", 1, 1, 1, -1, 0)]
        [TestCase("X", 1, 1, 1, 1, -1)]
        public void InvalidDefinitionCancelsEarlierChoice(string id, int d, int h, int minutes, int price, int stock)
        {
            var invalid = new Insert(id, d, h, minutes, price, stock);
            var result = Select(Pallets, 50, 100, 2, 5, new[] { Exact, invalid });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.Choice);
        }
    }
}
