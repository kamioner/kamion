using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlassArtSlots;

namespace Game.Tests
{
    // WORKING_VALUE: all scenario dimensions in mm.
    public sealed class B5504Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void EmptyCrateUsesNoGuards()
        {
            var result = Evaluate(Pallets, new Pane[0], 0, 3, 5);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(0L, result.Plan.Value.OccupiedMm);
            Assert.IsTrue(result.Plan.Value.Fits);
        }

        [Test]
        public void SinglePaneUsesBothGuardsAndNoSpacer()
        {
            var panes = new[] { new Pane("A", 4) };
            var exact = Evaluate(Pallets, panes, 14, 3, 5).Plan.Value;
            Assert.AreEqual(14L, exact.OccupiedMm);
            Assert.IsNull(exact.FirstOverLimitId);
            Assert.AreEqual("A", Evaluate(Pallets, panes, 13, 3, 5).Plan.Value.FirstOverLimitId);
        }

        [Test]
        public void PreservesOrderAndCountsPastFirstExcess()
        {
            var panes = new[] { new Pane("z", 4), new Pane("B", 6), new Pane("b", 2) };
            var plan = Evaluate(Pallets, panes, 22, 3, 5).Plan.Value;
            Assert.AreEqual(28L, plan.OccupiedMm);
            Assert.AreEqual("B", plan.FirstOverLimitId);
            Assert.IsFalse(plan.Fits);
            Assert.AreEqual(plan, Evaluate(Pallets, panes, 22, 3, 5).Plan.Value);
            Assert.AreEqual("b", Evaluate(Pallets, panes, 23, 3, 5).Plan.Value.FirstOverLimitId);
            Assert.IsTrue(Evaluate(Pallets, panes, 28, 3, 5).Plan.Value.Fits);
            Assert.AreEqual("z", panes[0].Id);
            Assert.AreEqual("B", panes[1].Id);
            Assert.AreEqual("b", panes[2].Id);
        }

        [Test]
        public void LargeDimensionsDoNotWrap()
        {
            const int max = int.MaxValue;
            var plan = Evaluate(Pallets, new[] { new Pane("A", max), new Pane("B", max) },
                max, max, max).Plan.Value;
            Assert.AreEqual(5L * max, plan.OccupiedMm);
            Assert.AreEqual("A", plan.FirstOverLimitId);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Evaluate(null, null, -1, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var missing = Evaluate(CargoFit.Feature.Refrigeration, new Pane[0], 1, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Plan);
        }

        [Test]
        public void InvalidInputHasNoPartialPlan()
        {
            var invalid = Evaluate(Pallets, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, invalid.Status);
            Assert.IsNull(invalid.Plan);
            var a = new Pane("A", 1);
            Assert.IsNull(Evaluate(Pallets, new[] { a, a }, 0, 0, 0).Plan);
            Assert.IsNull(Evaluate(Pallets, new[] { new Pane(" ", 1) }, 1, 0, 0).Plan);
            Assert.IsNull(Evaluate(Pallets, new[] { new Pane("A", 0) }, 1, 0, 0).Plan);
            Assert.IsNull(Evaluate(Pallets, new[] { a }, -1, 0, 0).Plan);
            Assert.IsNull(Evaluate(Pallets, new[] { a }, 1, -1, 0).Plan);
            Assert.IsNull(Evaluate(Pallets, new[] { a }, 1, 0, -1).Plan);
        }
    }
}
