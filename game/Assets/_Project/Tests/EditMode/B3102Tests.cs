using System.Collections.Generic;
using NUnit.Framework;
using Mix = Game.Gameplay.IceCreamMixBoxes;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All fixtures are WORKING_VALUE.
    public class B3102Tests
    {
        private const Feature Both = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            foreach (Feature? declared in new Feature?[] { null, Feature.None, Feature.Pallets, Feature.Refrigeration })
            {
                var result = Mix.Calculate(null, null, declared);
                Assert.AreEqual(declared.HasValue ? Mix.Outcome.Incompatible : Mix.Outcome.Unknown, result.Status);
                Assert.IsNull(result.Remaining);
                Assert.AreEqual(0L, result.Boxes);
            }
        }

        [Test]
        public void LimitingFlavourDeterminesCountAndUnusedStockSurvives()
        {
            var stock = new Dictionary<string, long> { ["W"] = 11, ["M"] = 7, ["K"] = 4 };
            var recipe = new Dictionary<string, long> { ["W"] = 2, ["M"] = 3 };
            var result = Mix.Calculate(stock, recipe, Both);
            Assert.AreEqual(Mix.Outcome.Success, result.Status);
            Assert.AreEqual(2L, result.Boxes);
            CollectionAssert.AreEqual(new[] { "K", "M", "W" }, result.Remaining.Keys);
            CollectionAssert.AreEqual(new long[] { 4, 1, 7 }, result.Remaining.Values);
            Assert.AreEqual(11L, stock["W"]);
            Assert.AreEqual(3L, recipe["M"]);
        }

        [Test]
        public void SurplusCannotReplaceMissingFlavour()
        {
            var stock = new Dictionary<string, long>(System.StringComparer.OrdinalIgnoreCase) { ["W"] = long.MaxValue };
            var recipe = new Dictionary<string, long> { ["W"] = 1, ["w"] = 1 };
            var result = Mix.Calculate(stock, recipe, Both);
            Assert.AreEqual(Mix.Outcome.NoSolution, result.Status);
            Assert.AreEqual(0L, result.Boxes);
            Assert.AreEqual(0L, result.Remaining["w"]);
            Assert.AreEqual(long.MaxValue, result.Remaining["W"]);
            Assert.AreEqual(1, stock.Count);
        }

        [Test]
        public void RejectsInvalidQuantitiesAndIds()
        {
            var valid = new Dictionary<string, long> { ["W"] = 1 };
            Assert.AreEqual(Mix.Outcome.InvalidInput, Mix.Calculate(null, valid, Both).Status);
            Assert.AreEqual(Mix.Outcome.InvalidInput, Mix.Calculate(valid, null, Both).Status);
            Assert.AreEqual(Mix.Outcome.InvalidInput, Mix.Calculate(valid, new Dictionary<string, long>(), Both).Status);
            Assert.AreEqual(Mix.Outcome.InvalidInput, Mix.Calculate(valid, new Dictionary<string, long> { ["W"] = 0 }, Both).Status);
            foreach (var bad in new[] { new Dictionary<string, long> { [" "] = 1 }, new Dictionary<string, long> { ["M"] = -1 } })
            {
                Assert.AreEqual(Mix.Outcome.InvalidInput, Mix.Calculate(valid, bad, Both).Status);
                Assert.AreEqual(Mix.Outcome.InvalidInput, Mix.Calculate(bad, valid, Both).Status);
            }
        }

        [Test]
        public void MaximumCountFits()
        {
            var stock = new Dictionary<string, long> { ["W"] = long.MaxValue };
            var result = Mix.Calculate(stock, new Dictionary<string, long> { ["W"] = 1 }, Both);
            Assert.AreEqual(Mix.Outcome.Success, result.Status);
            Assert.AreEqual(long.MaxValue, result.Boxes);
            Assert.AreEqual(0L, result.Remaining["W"]);
        }
    }
}
