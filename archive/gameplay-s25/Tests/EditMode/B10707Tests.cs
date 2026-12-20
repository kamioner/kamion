using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BirdingRingCaseSlots;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional dimensions in mm and masses in g.
    public class B10707Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly (string, int, int)[] slots = { ("S", 40, 20), ("T", 60, 30) };
        readonly (string, string, int, int, long)[] cases =
            { ("b", "T", 50, 25, 600), ("A", "S", 40, 20, 300) };

        [Test]
        public void ExactLimitsFit()
        {
            var answer = Check(Pallets | CargoFit.Feature.LooseBulk, "P", 100, 1000, slots, cases);
            Assert.AreEqual(CargoFit.Verdict.Compatible, answer.Status);
            Assert.AreEqual(1000L, answer.Plan.GrossG);
            Assert.IsTrue(answer.Plan.Fits);
            Assert.AreEqual(0, answer.Plan.Violations.Count);
        }

        [Test]
        public void TareAlonePushesGrossOverLimit()
        {
            var plan = Check(Pallets, "P", 101, 1000, slots, cases).Plan;
            Assert.AreEqual(1001L, plan.GrossG);
            Assert.IsFalse(plan.Fits);
            Assert.AreEqual(1, plan.Violations.Count);
            Assert.AreEqual((Issue.GrossMass, "P", (string)null, (string)null), plan.Violations[0]);
        }

        [Test]
        public void AllIssuesRepeatInOrdinalOrderWithoutMutation()
        {
            var input = new[] { ("a", "S", 41, 20, 600L), ("Z", "S", 42, 21, 300L) };
            var original = input.Clone();
            var originalSlots = slots.Clone();
            var expected = new[]
            {
                (Issue.Length, "P", "Z", "S"),
                (Issue.Width, "P", "Z", "S"),
                (Issue.SharedSlot, "P", "Z", "S"),
                (Issue.Length, "P", "a", "S"),
                (Issue.SharedSlot, "P", "a", "S"),
                (Issue.GrossMass, "P", null, null)
            };
            var first = Check(Pallets, "P", 101, 1000, slots, input).Plan;
            var second = Check(Pallets, "P", 101, 1000, slots, input).Plan;
            Assert.AreEqual(expected, first.Violations);
            Assert.AreEqual(expected, second.Violations);
            Assert.AreEqual(first.GrossG, second.GrossG);
            Assert.AreEqual(original, input);
            Assert.AreEqual(originalSlots, slots);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Check(null, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var rejected = Check(CargoFit.Feature.None, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Plan);
        }

        [Test]
        public void RejectsInvalidIdsReferencesAndRanges()
        {
            Assert.Throws<ArgumentException>(() => Check(Pallets, " ", 0, 1, slots, cases));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, new[] { slots[0], slots[0] }, cases));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, slots, new[] { cases[0], cases[0] }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, slots, new[] { ("x", "s", 1, 1, 1L) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, slots, new[] { ("x", "S", 0, 1, 1L) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, slots, new[] { ("x", "S", 1, 1, 0L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", -1, 1, slots, cases));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", 0, 0, slots, cases));
        }

        [Test]
        public void GrossCannotWrap()
        {
            Assert.Throws<OverflowException>(() => Check(Pallets, "P", long.MaxValue, long.MaxValue, slots, cases));
        }
    }
}
