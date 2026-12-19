using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BowlingLanePairs;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic recipes and inventories.
    public class B6701Tests
    {
        private static Part[] Recipe() => new[]
        {
            new Part("tor", 0, 1), new Part("Sterownik", 1, 0), new Part("uchwyt", 1, 2)
        };

        [Test]
        public void OddLaneStockLeavesOneUnused()
        {
            var stock = new Dictionary<string, long> { ["tor"] = 5, ["Sterownik"] = 4, ["uchwyt"] = 20 };
            var result = Calculate(Feature.Pallets | Feature.Refrigeration, Recipe(), stock);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(2L, result.Operation.FullPairs);
            CollectionAssert.AreEqual(new[] { "tor" }, result.Operation.LimitingIds);
        }

        [Test]
        public void MissingControllerPreventsAssembly()
        {
            var stock = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase)
                { ["tor"] = 6, ["sterownik"] = 3, ["uchwyt"] = 15 };
            var result = Calculate(Feature.Pallets, Recipe(), stock);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(0L, result.Operation.FullPairs);
            CollectionAssert.AreEqual(new[] { "Sterownik" }, result.Operation.LimitingIds);
        }

        [Test]
        public void MixedRequirementCountsSharedUnitsOnce()
        {
            var stock = new Dictionary<string, long> { ["tor"] = 10, ["Sterownik"] = 5, ["uchwyt"] = 14 };
            var result = Calculate(Feature.Pallets, Recipe(), stock).Operation;
            Assert.AreEqual(2L, result.FullPairs);
            CollectionAssert.AreEqual(new[] { "uchwyt" }, result.LimitingIds);
        }

        [Test]
        public void AllTiesRepeatInOrdinalOrderWithoutMutatingInputs()
        {
            var recipe = Recipe();
            var stock = new Dictionary<string, long> { ["tor"] = 5, ["Sterownik"] = 2, ["uchwyt"] = 10 };
            for (int i = 0; i < 2; i++)
            {
                var result = Calculate(Feature.Pallets, recipe, stock).Operation;
                Assert.AreEqual(2L, result.FullPairs);
                CollectionAssert.AreEqual(new[] { "Sterownik", "tor", "uchwyt" }, result.LimitingIds);
                CollectionAssert.AreEqual(Recipe(), recipe);
                Assert.AreEqual(5L, stock["tor"]);
                Assert.AreEqual(2L, stock["Sterownik"]);
                Assert.AreEqual(10L, stock["uchwyt"]);
            }
        }

        [Test]
        public void NoDeclarationOrUnknownBitsStopBeforeOperation()
        {
            foreach (var declared in new Feature?[] { null, (Feature)9 })
            {
                var result = Calculate(declared, null, null);
                Assert.AreEqual(Verdict.Unknown, result.Status);
                Assert.IsNull(result.Operation);
            }
        }

        [Test]
        public void NoPalletSupportStopsBeforeOperation()
        {
            var result = Calculate(Feature.None, null, null);
            Assert.AreEqual(Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Operation);
        }

        [Test]
        public void InvalidDefinitionsAndStockAreRejected()
        {
            var stock = new Dictionary<string, long>();
            void Run(params Part[] parts) => Calculate(Feature.Pallets, parts, stock);
            Assert.Throws<ArgumentNullException>(() => Run(null));
            Assert.Throws<ArgumentNullException>(() => Calculate(Feature.Pallets, Recipe(), null));
            Assert.Throws<ArgumentException>(() => Run());
            Assert.Throws<ArgumentException>(() => Run(new Part(" ", 1, 0)));
            Assert.Throws<ArgumentException>(() => Run(new Part("a", 1, 0), new Part("a", 0, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Part("a", 0, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Part("a", -1, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Part("a", 3, -1)));
            stock["tor"] = -1;
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(Recipe()));
        }

        [Test]
        public void LimitsOfLongAreChecked()
        {
            var stock = new Dictionary<string, long> { ["a"] = long.MaxValue };
            var result = Calculate(Feature.Pallets, new[] { new Part("a", 1, 0) }, stock).Operation;
            Assert.AreEqual(long.MaxValue, result.FullPairs);
            CollectionAssert.AreEqual(new[] { "a" }, result.LimitingIds);
            void Run(Part part) => Calculate(Feature.Pallets, new[] { part }, stock);
            Assert.Throws<OverflowException>(() => Run(new Part("a", 0, long.MaxValue)));
            Assert.Throws<OverflowException>(() => Run(new Part("a", long.MaxValue, 1)));
        }
    }
}
