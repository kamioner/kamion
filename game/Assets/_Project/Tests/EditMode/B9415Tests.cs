using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LetterpressHireRefund;

namespace Game.Tests.EditMode
{
    public class B9415Tests
    {
        // WORKING_VALUE: all fixture amounts are in grosze.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PartialDamageAndMissingCrate()
        {
            var result = Calculate(Pallets, new[] {
                new Crate("A", 500, true, 120), new Crate("B", 300, false, 10)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var plan = result.Plan;
            Assert.AreEqual(2, plan.Lines.Count);
            Assert.AreEqual(380L, plan.Lines[0].RefundGrosz);
            Assert.AreEqual(120L, plan.Lines[0].DeductionGrosz);
            Assert.AreEqual(0L, plan.Lines[1].RefundGrosz);
            Assert.AreEqual(300L, plan.Lines[1].DeductionGrosz);
            Assert.AreEqual(380L, plan.RefundGrosz);
            Assert.AreEqual(420L, plan.DeductionGrosz);
        }

        [Test]
        public void ExcessDamageCannotConsumeAnotherDeposit()
        {
            var plan = Calculate(Pallets, new[] {
                new Crate("A", 100, true, long.MaxValue), new Crate("B", 600, true, 0)
            }).Plan;
            Assert.AreEqual(100L, plan.Lines[0].DeductionGrosz);
            Assert.AreEqual(0L, plan.Lines[0].RefundGrosz);
            Assert.AreEqual(600L, plan.Lines[1].RefundGrosz);
            Assert.AreEqual(0L, plan.Lines[1].DeductionGrosz);
            Assert.AreEqual(600L, plan.RefundGrosz);
            Assert.AreEqual(100L, plan.DeductionGrosz);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Calculate(null, null);
            var incompatible = Calculate(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var a = new Crate("A", 1, true, 0);
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { a, a }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Crate(" ", 1, true, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { new Crate("A", -1, true, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { new Crate("A", 1, false, -1) }));
        }

        [Test]
        public void BothTotalsAreChecked()
        {
            foreach (bool returned in new[] { true, false })
            {
                Assert.Throws<OverflowException>(() => Calculate(Pallets, new[] {
                    new Crate("A", long.MaxValue, returned, 0), new Crate("B", 1, returned, 0)
                }));
            }
        }

        [Test]
        public void RepeatableOrdinalOrderPreservesInput()
        {
            var input = new[] { new Crate("a", 0, true, 0), new Crate("Z", 5, true, 5) };
            var first = Calculate(Pallets, input).Plan;
            var second = Calculate(Pallets, input).Plan;
            Assert.AreEqual("a", input[0].Id);
            Assert.AreEqual("Z", first.Lines[0].Id);
            Assert.AreEqual("a", first.Lines[1].Id);
            Assert.AreEqual(first.Lines[0], second.Lines[0]);
            Assert.AreEqual(first.Lines[1], second.Lines[1]);
            Assert.AreEqual(first.RefundGrosz, second.RefundGrosz);
            Assert.AreEqual(first.DeductionGrosz, second.DeductionGrosz);
        }
    }
}
