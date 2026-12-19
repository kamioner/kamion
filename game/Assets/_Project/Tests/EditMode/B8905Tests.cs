using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CycleStageKitSplit;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic crate masses and vehicle limits in grams.
    public class B8905Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void BestCutIsRepeatableAndPreservesOrder()
        {
            var crates = new[] { new Crate("z", 2), new Crate("A", 3), new Crate("a", 4), new Crate("b", 1) };
            var original = (Crate[])crates.Clone();
            var result = Solve(crates, 10, 10, Pallets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual((2, 5L, 5L), result.Plan);
            Assert.AreEqual(result, Solve(crates, 10, 10, Pallets));
            CollectionAssert.AreEqual(original, crates);
        }

        [Test]
        public void EarliestTieAndAsymmetricLimits()
        {
            var crates = new[] { new Crate("a", 4), new Crate("b", 2), new Crate("c", 4) };
            Assert.AreEqual((1, 4L, 6L), Solve(crates, 6, 6, Pallets).Plan);
            Assert.AreEqual((2, 6L, 4L), Solve(crates, 6, 4, Pallets).Plan);
        }

        [Test]
        public void CombinedCapacityDoesNotGuaranteeACut()
        {
            var crates = new[] { new Crate("a", 3), new Crate("b", 5), new Crate("c", 2) };
            var result = Solve(crates, 5, 5, Pallets);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void BothVehiclesNeedAtLeastOneCrate()
        {
            Assert.AreEqual(Outcome.Infeasible, Solve(new Crate[0], 1, 1, Pallets).Status);
            Assert.AreEqual(Outcome.Infeasible, Solve(new[] { new Crate("a", 1) }, 1, 1, Pallets).Status);
        }

        [Test]
        public void InvalidInputsHaveNoPlan()
        {
            var a = new Crate("a", 1);
            var pair = new[] { a, new Crate("b", 1) };
            Invalid(null);
            Invalid(pair, -1, 1);
            Invalid(pair, 1, -1);
            Invalid(new[] { a, a });
            Invalid(new[] { a, new Crate(null, 1) });
            Invalid(new[] { a, new Crate(" ", 1) });
            Invalid(new[] { a, new Crate("b", 0) });
            Invalid(new[] { a, new Crate("b", -1) });
            Invalid(new[] { a, new Crate("b", long.MaxValue) });
        }

        static void Invalid(Crate[] crates, long first = 1, long second = 1)
        {
            var result = Solve(crates, first, second, Pallets);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void MaximumTotalAndLimitsAreSafe()
        {
            var crates = new[] { new Crate("a", long.MaxValue - 1), new Crate("b", 1) };
            Assert.AreEqual((1, long.MaxValue - 1, 1L), Solve(crates, long.MaxValue, long.MaxValue, Pallets).Plan);
        }

        [Test]
        public void CargoFitBlocksBeforeValidation()
        {
            var unknown = Solve(null, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var denied = Solve(new[] { new Crate("a", 1), new Crate("b", 1) }, 1, 1, CargoFit.Feature.None);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Fit);
            Assert.AreEqual(Outcome.Blocked, denied.Status);
            Assert.IsNull(denied.Plan);
        }
    }
}
