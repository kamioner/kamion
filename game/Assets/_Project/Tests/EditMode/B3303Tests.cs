using NUnit.Framework;
using Game.Gameplay;
using Counts = System.Collections.Generic.Dictionary<string, long>;
using static Game.Gameplay.LibrarySeriesKit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic inventory and kit requirements.
    public class B3303Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void LimitingVolumeSetsMaximum()
        {
            var stock = new Counts { ["b"] = 7, ["A"] = 11, ["C"] = 4 };
            var needs = new Counts { ["A"] = 2, ["b"] = 3 };
            var result = Calculate(Pallets, stock, needs);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(2L, result.Kits);
            Assert.AreEqual("A,C,b", string.Join(",", result.Remaining.Keys));
            Assert.AreEqual(7L, result.Remaining["A"]);
            Assert.AreEqual(1L, result.Remaining["b"]);
            Assert.AreEqual(4L, result.Remaining["C"]);
            Assert.AreEqual(11L, stock["A"]);
            Assert.AreEqual(7L, stock["b"]);
            Assert.AreEqual(3L, needs["b"]);
        }

        [Test]
        public void MissingVolumeCannotBeSubstituted()
        {
            var stock = new Counts(System.StringComparer.OrdinalIgnoreCase) { ["A"] = 100 };
            var result = Calculate(Pallets, stock, new Counts { ["A"] = 1, ["a"] = 1 });
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.AreEqual(0L, result.Kits);
            Assert.AreEqual(100L, result.Remaining["A"]);
            Assert.AreEqual(0L, result.Remaining["a"]);
            Assert.AreEqual(1, stock.Count);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Calculate(null, null, null);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.AreEqual(null, unknown.Kits);
            Assert.AreEqual(null, unknown.Remaining);
            var rejected = Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(Outcome.Incompatible, rejected.Status);
            Assert.AreEqual(null, rejected.Kits);
            Assert.AreEqual(null, rejected.Remaining);
        }

        [Test]
        public void InvalidDataIncludesBadRequirementAfterShortage()
        {
            var one = new Counts { ["A"] = 1 };
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, null, one).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, one, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, one, new Counts()).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, new Counts { [""] = 1 }, one).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, one, new Counts { [" "] = 1 }).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, new Counts { ["A"] = -1 }, one).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, one, new Counts { ["A"] = -1 }).Status);
            var bad = Calculate(Pallets, one, new Counts { ["B"] = 1, ["C"] = 0 });
            Assert.AreEqual(Outcome.InvalidData, bad.Status);
            Assert.AreEqual(null, bad.Kits);
            Assert.AreEqual(null, bad.Remaining);
        }

        [Test]
        public void MaximumStockUsesExactIntegerDivision()
        {
            var stock = new Counts { ["A"] = long.MaxValue };
            var result = Calculate(Pallets, stock, new Counts { ["A"] = 2 });
            Assert.AreEqual(long.MaxValue / 2, result.Kits);
            Assert.AreEqual(1L, result.Remaining["A"]);
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, stock, new Counts { ["A"] = 1 }).Kits);
        }
    }
}
