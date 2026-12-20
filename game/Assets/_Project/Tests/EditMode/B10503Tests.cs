using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.JudoBorderStripCut;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional roll dimensions and orders.
    public class B10503Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ShortageKeepsPerRollRemaindersAndOrdinalOrder()
        {
            var rolls = new[] { new Roll("a", 97, 2, 5), new Roll("Z", 340, 10, 15) };
            var result = Calculate(Pallets, rolls, 100, 5, 5);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(3L, result.Plan.TotalStrips);
            Assert.AreEqual(2L, result.Plan.MissingStrips);
            Assert.AreEqual(2, result.Plan.Rolls.Count);
            Assert.AreEqual(("Z", 3, 5), result.Plan.Rolls[0]);
            Assert.AreEqual(("a", 0, 90), result.Plan.Rolls[1]);
        }

        [Test]
        public void ExactEdgeRequiresNoTrailingKerf()
        {
            var rolls = new[] { new Roll("A", 320, 10, 0), new Roll("B", 319, 10, 0) };
            var plan = Calculate(Pallets, rolls, 100, 5, 1).Plan;
            Assert.AreEqual(("A", 3, 0), plan.Rolls[0]);
            Assert.AreEqual(("B", 2, 104), plan.Rolls[1]);
            Assert.AreEqual(5L, plan.TotalStrips);
            Assert.AreEqual(0L, plan.MissingStrips);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Calculate(null, null, 0, 0, 0);
            var rejected = Calculate(CargoFit.Feature.None, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Verdict);
            Assert.IsNull(rejected.Plan);
        }

        [Test]
        public void RejectsInvalidOrderAndRolls()
        {
            var r = new Roll("A", 10, 0, 0);
            var rolls = new[] { r };
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, 1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rolls, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rolls, 1, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rolls, 1, 0, -1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { r, r }, 1, 0, 0));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Roll(" ", 1, 0, 0) }, 1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Calculate(Pallets, new[] { new Roll("A", int.MaxValue, int.MaxValue, 1) }, 1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Calculate(Pallets, new[] { new Roll("A", 1, -1, 0) }, 1, 0, 0));
        }

        [Test]
        public void RepeatsWithoutSortingInputOrCombiningScraps()
        {
            var rolls = new[] { new Roll("b", 9, 0, 0), new Roll("A", 9, 0, 0) };
            var first = Calculate(Pallets, rolls, 10, 0, 1).Plan;
            var second = Calculate(Pallets, rolls, 10, 0, 1).Plan;
            Assert.AreEqual("b", rolls[0].Id);
            Assert.AreEqual(1L, first.MissingStrips);
            Assert.AreEqual(first.Rolls, second.Rolls);
            Assert.AreEqual(first.TotalStrips, second.TotalStrips);
            Assert.AreEqual(first.MissingStrips, second.MissingStrips);
        }

        [Test]
        public void WidensDimensionsAndTotals()
        {
            const int Max = int.MaxValue;
            var rolls = new[] { new Roll("A", Max, 0, 0), new Roll("B", Max, 0, 0) };
            var plan = Calculate(Pallets, rolls, 1, 0, long.MaxValue).Plan;
            Assert.AreEqual(2L * Max, plan.TotalStrips);
            Assert.AreEqual(long.MaxValue - 2L * Max, plan.MissingStrips);
            Assert.AreEqual(("A", 1, 0), Calculate(Pallets, rolls, Max, Max, 0).Plan.Rolls[0]);
        }
    }
}
