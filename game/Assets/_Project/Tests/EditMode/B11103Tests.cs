using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DartsOcheMatCuts;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional roll dimensions and orders.
    public class B11103Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ShortageAndTailsAreRepeatableWithoutReorderingInput()
        {
            var rolls = new[] { new Roll("a", 220, 5, 3), new Roll("Z", 340, 10, 5) };
            for (int i = 0; i < 2; i++)
            {
                var result = Calculate(Pallets, rolls, 100, 4, 7);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                var plan = result.Plan;
                Assert.AreEqual(5L, plan.TotalStrips);
                Assert.AreEqual(2L, plan.Missing);
                Assert.IsFalse(plan.CanFulfill);
                Assert.AreEqual(2, plan.Cuts.Count);
                Assert.AreEqual("Z", plan.Cuts[0].Id);
                Assert.AreEqual(3, plan.Cuts[0].Strips);
                Assert.AreEqual(17, plan.Cuts[0].TailMm);
                Assert.AreEqual("a", plan.Cuts[1].Id);
                Assert.AreEqual(2, plan.Cuts[1].Strips);
                Assert.AreEqual(8, plan.Cuts[1].TailMm);
                Assert.AreEqual("a", rolls[0].Id);
            }
        }

        [TestCase(308, 3, 0)]
        [TestCase(307, 2, 103)]
        [TestCase(99, 0, 99)]
        [TestCase(100, 1, 0)]
        public void KerfOnlyBetweenStrips(int length, int strips, int tail)
        {
            var cut = Calculate(Pallets, new[] { new Roll("R", length, 0, 0) }, 100, 4, 1).Plan.Cuts[0];
            Assert.AreEqual(strips, cut.Strips);
            Assert.AreEqual(tail, cut.TailMm);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Calculate(null, null, 0, -1, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var blocked = Calculate(CargoFit.Feature.None, null, 0, -1, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Plan);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var r = new Roll("R", 10, 0, 0);
            var input = new[] { r };
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, 1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, input, 0, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, input, 1, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, input, 1, 0, -1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { r, r }, 1, 0, 1));
            foreach (var bad in new[] { new Roll(" ", 1, 0, 0), new Roll("X", 0, 0, 0),
                new Roll("X", 1, -1, 0), new Roll("X", 1, 0, -1),
                new Roll("X", int.MaxValue, int.MaxValue, 1) })
                Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { bad }, 1, 0, 1));
        }

        [Test]
        public void WideArithmeticAndSurplus()
        {
            const int max = int.MaxValue;
            var input = new[] { new Roll("A", max, 0, 0), new Roll("B", max, 0, 0) };
            var plan = Calculate(Pallets, input, 1, 0, 1).Plan;
            Assert.AreEqual(2L * max, plan.TotalStrips);
            Assert.AreEqual(0L, plan.Missing);
            Assert.IsTrue(plan.CanFulfill);
            Assert.AreEqual(2L, Calculate(Pallets, input, max, max, 2).Plan.TotalStrips);
        }
    }
}
