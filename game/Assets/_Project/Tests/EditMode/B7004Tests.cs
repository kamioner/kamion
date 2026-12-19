using System;
using Game.Gameplay;
using NUnit.Framework;
using Part = Game.Gameplay.DetourKits.Part;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic part counts and orders.
    public sealed class B7004Tests
    {
        private const Feature Pallets = Feature.Pallets;
        private static readonly Part[] Recipe = { new Part("panel", 2), new Part("foot", 3) };

        [Test]
        public void OrderCapsProductionAndLeavesUnrelatedStock()
        {
            var stock = new[] { new Part("panel", 8), new Part("foot", 9), new Part("lamp", 1) };
            var result = DetourKits.Calculate(Pallets | Feature.Refrigeration, 2, Recipe, stock);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Plan.CompleteKits);
            Assert.AreEqual(4, result.Plan.Remaining["panel"]);
            Assert.AreEqual(3, result.Plan.Remaining["foot"]);
            Assert.AreEqual(1, result.Plan.Remaining["lamp"]);
            Assert.AreEqual(0, result.Plan.Missing.Count);
        }

        [Test]
        public void TwoConstraintsLeaveFragmentsAndBothDeficits()
        {
            var stock = new[] { new Part("panel", 5), new Part("foot", 6) };
            var plan = DetourKits.Calculate(Pallets, 4, Recipe, stock).Plan;
            Assert.AreEqual(2, plan.CompleteKits);
            Assert.AreEqual(1, plan.Remaining["panel"]);
            Assert.AreEqual(0, plan.Remaining["foot"]);
            Assert.AreEqual(3L, plan.Missing["panel"]);
            Assert.AreEqual(6L, plan.Missing["foot"]);
            Assert.AreEqual("foot,panel", string.Join(",", plan.Missing.Keys));
        }

        [Test]
        public void MissingPartPreventsAnyConsumption()
        {
            var plan = DetourKits.Calculate(Pallets, 3, Recipe, new[] { new Part("panel", 6) }).Plan;
            Assert.AreEqual(0, plan.CompleteKits);
            Assert.AreEqual(6, plan.Remaining["panel"]);
            Assert.AreEqual(0, plan.Remaining["foot"]);
            Assert.AreEqual(1, plan.Missing.Count);
            Assert.AreEqual(9L, plan.Missing["foot"]);
        }

        [Test]
        public void ZeroOrderLeavesStock()
        {
            var plan = DetourKits.Calculate(Pallets, 0, Recipe, new[] { new Part("foot", 1) }).Plan;
            Assert.AreEqual(0, plan.CompleteKits);
            Assert.AreEqual(1, plan.Remaining["foot"]);
            Assert.AreEqual(0, plan.Missing.Count);
        }

        [Test]
        public void MaximumDemandUsesWideArithmetic()
        {
            var parts = new[] { new Part("bolt", int.MaxValue) };
            var plan = DetourKits.Calculate(Pallets, int.MaxValue, parts, parts).Plan;
            Assert.AreEqual(1, plan.CompleteKits);
            Assert.AreEqual(0, plan.Remaining["bolt"]);
            Assert.AreEqual((long)int.MaxValue * (int.MaxValue - 1), plan.Missing["bolt"]);
        }

        [Test]
        public void CargoRejectionPrecedesPlanning()
        {
            foreach (Feature? declaration in new Feature?[] { null, (Feature)8, Feature.None, Feature.LooseBulk })
            {
                var result = DetourKits.Calculate(declaration, 1, null, null);
                var expected = declaration == null || declaration == (Feature)8 ? Verdict.Unknown : Verdict.Incompatible;
                Assert.AreEqual(expected, result.Status);
                Assert.IsNull(result.Plan);
            }
        }

        [Test]
        public void InvalidInputsAreDistinctFromShortage()
        {
            var empty = Array.Empty<Part>();
            var duplicate = new[] { Recipe[0], Recipe[0] };
            Assert.Throws<ArgumentNullException>(() => DetourKits.Calculate(Pallets, 1, null, empty));
            Assert.Throws<ArgumentNullException>(() => DetourKits.Calculate(Pallets, 1, Recipe, null));
            Assert.Throws<ArgumentException>(() => DetourKits.Calculate(Pallets, 1, empty, empty));
            Assert.Throws<ArgumentException>(() => DetourKits.Calculate(Pallets, 1, duplicate, empty));
            Assert.Throws<ArgumentException>(() => DetourKits.Calculate(Pallets, 1, Recipe, duplicate));
            Assert.Throws<ArgumentOutOfRangeException>(() => DetourKits.Calculate(Pallets, -1, Recipe, empty));
            var zero = new[] { new Part("x", 0) };
            var negative = new[] { new Part("x", -1) };
            Assert.Throws<ArgumentOutOfRangeException>(() => DetourKits.Calculate(Pallets, 1, zero, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => DetourKits.Calculate(Pallets, 1, Recipe, negative));
            foreach (string id in new[] { null, "", " ", " x", "x " })
            {
                var bad = new[] { new Part(id, 1) };
                Assert.Throws<ArgumentException>(() => DetourKits.Calculate(Pallets, 1, bad, empty));
                Assert.Throws<ArgumentException>(() => DetourKits.Calculate(Pallets, 1, Recipe, bad));
            }
        }

        [Test]
        public void RepeatableOrdinalBalancesWithoutInputChanges()
        {
            var stock = new[] { new Part("panel", 8), new Part("foot", 3), new Part("Panel", 0) };
            var recipe = (Part[])Recipe.Clone();
            var original = (Part[])stock.Clone();
            var first = DetourKits.Calculate(Pallets, 3, recipe, stock).Plan;
            var second = DetourKits.Calculate(Pallets, 3, recipe, stock).Plan;
            Assert.AreEqual(1, first.CompleteKits);
            Assert.AreEqual("Panel,foot,panel", string.Join(",", first.Remaining.Keys));
            Assert.AreEqual(first.CompleteKits, second.CompleteKits);
            Assert.AreEqual(first.Remaining, second.Remaining);
            Assert.AreEqual(first.Missing, second.Missing);
            Assert.AreEqual(Recipe, recipe);
            Assert.AreEqual(original, stock);
        }
    }
}
