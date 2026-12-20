using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DartsCaseSlotPack;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament manifest, mm and g.
    public class B11107Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private readonly Slot[] slots = { new Slot("2", 160, 30), new Slot("1", 150, 25) };
        private readonly Case[] cases = { new Case("a", "2", 160, 30, 400), new Case("Z", "1", 150, 25, 600) };

        [Test]
        public void ExactLimitsFit()
        {
            var result = Check(Pallets, "P", 200, 1200, slots, cases);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(1200L, result.Pack.GrossG);
            Assert.IsTrue(result.Pack.Feasible);
            Assert.AreEqual(0, result.Pack.Violations.Count);
        }

        [Test]
        public void TareAloneCrossesLimit()
        {
            var pack = Check(Pallets, "P", 201, 1200, slots, cases).Pack;
            Assert.AreEqual(1201L, pack.GrossG);
            Assert.IsFalse(pack.Feasible);
            Assert.AreEqual(1, pack.Violations.Count);
            Assert.AreEqual((Reason.GrossMass, "P", (string)null, (string)null), pack.Violations[0]);
        }

        [Test]
        public void AllConflictsRepeatInOrdinalOrderWithoutMutation()
        {
            var input = new[] { new Case("a", "1", 151, 26, 400), cases[1] };
            var first = Check(Pallets, "P", 201, 1200, slots, input).Pack;
            var second = Check(Pallets, "P", 201, 1200, slots, input).Pack;
            Assert.AreEqual(5, first.Violations.Count);
            Assert.AreEqual((Reason.SharedSlot, "P", "Z", "1"), first.Violations[0]);
            Assert.AreEqual((Reason.SharedSlot, "P", "a", "1"), first.Violations[1]);
            Assert.AreEqual((Reason.Length, "P", "a", "1"), first.Violations[2]);
            Assert.AreEqual((Reason.Thickness, "P", "a", "1"), first.Violations[3]);
            Assert.AreEqual((Reason.GrossMass, "P", (string)null, (string)null), first.Violations[4]);
            CollectionAssert.AreEqual(first.Violations, second.Violations);
            Assert.AreEqual("a", input[0].Id);
            Assert.AreEqual("2", slots[0].Id);
        }

        [Test]
        public void GatePrecedesManifestValidation()
        {
            var unknown = Check(null, null, -1, 0, null, null);
            var incompatible = Check(CargoFit.Feature.None, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Pack);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Pack);
        }

        [Test]
        public void RejectsMalformedManifest()
        {
            Assert.Throws<ArgumentException>(() => Check(Pallets, " ", 0, 1, slots, cases));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, new[] { slots[0], slots[0] }, cases));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, slots, new[] { cases[0], cases[0] }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, slots, new[] { new Case("x", "3", 1, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, slots, new[] { new Case("x", "1", 0, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, slots, new[] { new Case("x", "1", 1, 1, -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", -1, 1, slots, cases));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", 0, 0, slots, cases));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, "P", 0, 1, null, cases));
        }

        [Test]
        public void GrossCannotWrap()
        {
            Assert.IsTrue(Check(Pallets, "P", long.MaxValue - 1000, long.MaxValue, slots, cases).Pack.Feasible);
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", long.MaxValue - 999, long.MaxValue, slots, cases));
        }
    }
}
