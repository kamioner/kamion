using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardRootWrap;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample diameters in mm and stock counts.
    public sealed class B8106Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void LargestFirstWithExactFitSubstitutionAndShortage()
        {
            var roots = new[] { new Root("small", 50), new Root("b", 80),
                new Root("large", 100), new Root("a", 80), new Root("c", 80) };
            var stock = new[] { new Sleeve("L", 100, 2), new Sleeve("S", 50, 2),
                new Sleeve("M", 80, 1), new Sleeve("empty", 90, 0) };
            var originalRoots = (Root[])roots.Clone();
            var originalStock = (Sleeve[])stock.Clone();
            var result = Assign(Pallets | CargoFit.Feature.Refrigeration, roots, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(new[] { ("large", "L"), ("a", "M"), ("b", "L"),
                ("c", (string)null), ("small", "S") }, result.Outcome.Assignments);
            Assert.AreEqual(1, result.Outcome.ShortageCount);
            Assert.AreEqual(new[] { new Sleeve("S", 50, 1), new Sleeve("M", 80, 0),
                new Sleeve("empty", 90, 0), new Sleeve("L", 100, 0) }, result.Outcome.Remaining);
            Assert.AreEqual(originalRoots, roots);
            Assert.AreEqual(originalStock, stock);
        }

        [Test]
        public void OrdinalTiesAreRepeatableAcrossPermutations()
        {
            var roots = new[] { new Root("a", 1), new Root("Z", 1) };
            var stock = new[] { new Sleeve("a", 1, 1), new Sleeve("Z", 1, 1) };
            var first = Assign(Pallets, roots, stock).Outcome;
            Array.Reverse(roots);
            Array.Reverse(stock);
            var second = Assign(Pallets, roots, stock).Outcome;
            Assert.AreEqual(new[] { ("Z", "Z"), ("a", "a") }, first.Assignments);
            Assert.AreEqual(first.Assignments, second.Assignments);
            Assert.AreEqual(first.Remaining, second.Remaining);
        }

        [Test]
        public void EmptyStockAndEmptyOrder()
        {
            var empty = Assign(Pallets, Array.Empty<Root>(), Array.Empty<Sleeve>()).Outcome;
            Assert.IsEmpty(empty.Assignments);
            Assert.AreEqual(0, empty.ShortageCount);
            var missing = Assign(Pallets, new[] { new Root("r", 1) }, Array.Empty<Sleeve>()).Outcome;
            Assert.AreEqual(1, missing.ShortageCount);
            Assert.IsNull(missing.Assignments[0].SleeveId);
        }

        [Test]
        public void MaximumValuesDoNotRequireSummingOrExpandingStock()
        {
            const int max = int.MaxValue;
            var result = Assign(Pallets, new[] { new Root("r", max) },
                new[] { new Sleeve("x", 1, max), new Sleeve("y", max, max) }).Outcome;
            Assert.AreEqual("y", result.Assignments[0].SleeveId);
            Assert.AreEqual(max, result.Remaining[0].Count);
            Assert.AreEqual(max - 1, result.Remaining[1].Count);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual((CargoFit.Verdict.Unknown, (Result)null), Assign(null, null, null));
            Assert.AreEqual((CargoFit.Verdict.Unknown, (Result)null), Assign((CargoFit.Feature)9, null, null));
            Assert.AreEqual((CargoFit.Verdict.Incompatible, (Result)null), Assign(CargoFit.Feature.None, null, null));
        }

        [Test]
        public void RejectsMalformedDefinitionsBeforeAllocation()
        {
            var roots = new[] { new Root("r", 10) };
            var stock = new[] { new Sleeve("s", 10, 1) };
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, stock));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, roots, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { roots[0], new Root("r", 5) }, stock));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, roots, new[] { stock[0], new Sleeve("s", 5, 0) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { new Root(" ", 1) }, stock));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { new Root("r", 0) }, stock));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, roots, new[] { new Sleeve(null, 5, 1) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, roots, new[] { new Sleeve("s", -1, 1) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, roots, new[] { new Sleeve("s", 5, -1) }));
        }
    }
}
