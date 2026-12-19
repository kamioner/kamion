using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MarketTreeHeight;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fikcyjne dane jarmarku.
    public sealed class B10301Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SortsStallsAndChoosesOnlyNeededHealthyTrees()
        {
            var stalls = new[] { new Stall("a", 900, 1100, 1), new Stall("Z", 1200, 1500, 2) };
            var trees = new[]
            {
                new Tree("z", "Z", 1501), new Tree("b", "Z", 1300),
                new Tree("c", "a", 1000), new Tree("A", "Z", 1199, true),
                new Tree("a", "Z", 1400), new Tree("B", "Z", 1200),
                new Tree("0", "Z", 1350, true)
            };
            var result = Evaluate(Pallets, stalls, trees);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Fulfilled, result.Status);
            Assert.AreEqual(2, result.Allocations.Count);
            var first = result.Allocations[0];
            Assert.AreEqual("Z", first.StallId);
            Assert.AreEqual(new[] { "B", "a" }, first.Selected);
            Assert.AreEqual(new[] { "A", "z" }, first.OutsideRange);
            Assert.AreEqual(0, first.Shortfall);
            var second = result.Allocations[1];
            Assert.AreEqual("a", second.StallId);
            Assert.AreEqual(new[] { "c" }, second.Selected);
            Assert.IsEmpty(second.OutsideRange);
            Assert.AreEqual(0, second.Shortfall);
        }

        [Test]
        public void UpperLimitFulfilsDemand()
        {
            var result = Evaluate(Pallets, new[] { new Stall("s", 1200, 1800, 1) },
                new[] { new Tree("top", "s", 1800) });
            Assert.AreEqual(Outcome.Fulfilled, result.Status);
            Assert.AreEqual(new[] { "top" }, result.Allocations[0].Selected);
            Assert.IsEmpty(result.Allocations[0].OutsideRange);
        }

        [Test]
        public void ReportsShortfallEvenWhenTotalDemandExceedsInt()
        {
            var stalls = new[] { new Stall("a", 900, 900, int.MaxValue), new Stall("b", 900, 900, 1) };
            var result = Evaluate(Pallets, stalls, new[] { new Tree("x", "a", 900), new Tree("y", "b", 900, true) });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(int.MaxValue - 1, result.Allocations[0].Shortfall);
            Assert.AreEqual(1, result.Allocations[1].Shortfall);
            Assert.IsEmpty(result.Allocations[1].OutsideRange);
            Assert.IsEmpty(result.Allocations[1].Selected);
        }

        [Test]
        public void ChecksEquipmentBeforeData()
        {
            var unknown = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsNull(unknown.Allocations);
            var missing = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.AreEqual(Outcome.Blocked, missing.Status);
            Assert.IsNull(missing.Allocations);
        }

        [Test]
        public void RejectsMalformedDataWithoutPartialResults()
        {
            var stall = new Stall("s", 900, 1200, 1);
            var valid = new[] { stall };
            var tree = new Tree("t", "s", 950);
            var empty = Array.Empty<Tree>();
            Invalid(null, empty);
            Invalid(valid, null);
            Invalid(Array.Empty<Stall>(), empty);
            Invalid(new[] { stall, stall }, empty);
            Invalid(new[] { new Stall(" ", 900, 1200, 1) }, empty);
            Invalid(new[] { new Stall("s", 0, 1200, 1) }, empty);
            Invalid(new[] { new Stall("s", 1201, 1200, 1) }, empty);
            Invalid(new[] { new Stall("s", 900, 1200, -1) }, empty);
            Invalid(valid, new[] { tree, tree });
            Invalid(valid, new[] { new Tree("", "s", 950) });
            Invalid(valid, new[] { new Tree("t", "S", 950) });
            Invalid(valid, new[] { new Tree("t", "s", 0) });
        }

        static void Invalid(Stall[] stalls, Tree[] trees)
        {
            var result = Evaluate(Pallets, stalls, trees);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Allocations);
        }

        [Test]
        public void RepeatableWithoutReorderingInput()
        {
            var stalls = new[] { new Stall("b", 900, 1000, 0), new Stall("a", 900, 1000, 1) };
            var trees = new[] { new Tree("z", "a", 950), new Tree("a", "a", 950), new Tree("x", "b", 990) };
            var first = Evaluate(Pallets, stalls, trees);
            var again = Evaluate(Pallets, stalls, trees);
            Assert.AreEqual(Outcome.Fulfilled, again.Status);
            Assert.AreEqual(first.Allocations[0].Selected, again.Allocations[0].Selected);
            Assert.IsEmpty(again.Allocations[1].Selected);
            Assert.AreEqual("b", stalls[0].Id);
            Assert.AreEqual("z", trees[0].Id);
            Array.Reverse(trees);
            Assert.AreEqual(first.Allocations[0].Selected, Evaluate(Pallets, stalls, trees).Allocations[0].Selected);
        }
    }
}
