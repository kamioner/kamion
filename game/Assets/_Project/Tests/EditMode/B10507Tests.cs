using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.JudoPadCrateSlots;

namespace Game.Tests.EditMode
{
    public class B10507Tests
    {
        // WORKING_VALUE: fictional tournament pallet.
        private static readonly (string, int, int)[] Slots = { ("S", 500, 20), ("T", 300, 30) };

        private static (string Id, Kind Kind, string SlotId, int Length, int Thickness, long Mass)[] Load() =>
            new[] { ("a", Kind.Pad, "S", 500, 20, 600L), ("Z", Kind.FoamWedge, "T", 300, 30, 200L) };

        [Test]
        public void ExactLimits()
        {
            var result = Check(CargoFit.Feature.Pallets, "P", 200, 1000, Slots, Load());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(1000L, result.Value.GrossG);
            Assert.IsTrue(result.Value.Feasible);
            Assert.IsEmpty(result.Value.Violations);
        }

        [Test]
        public void TareAloneCrossesLimit()
        {
            var result = Check(CargoFit.Feature.Pallets, "P", 201, 1000, Slots, Load()).Value;
            Assert.AreEqual(1001L, result.GrossG);
            Assert.IsFalse(result.Feasible);
            CollectionAssert.AreEqual(new[] { (Reason.GrossMass, "P", (string)null) }, result.Violations);
        }

        [Test]
        public void AllViolationsRepeatInOrdinalOrder()
        {
            var items = Load();
            items[0].Length++;
            items[0].Thickness++;
            items[1].SlotId = "S";
            var before = items.Clone();
            var first = Check(CargoFit.Feature.Pallets, "P", 201, 1000, Slots, items).Value;
            CollectionAssert.AreEqual(new[] {
                (Reason.GrossMass, "P", (string)null),
                (Reason.Thickness, "Z", "S"), (Reason.SharedSlot, "Z", "S"),
                (Reason.Length, "a", "S"), (Reason.Thickness, "a", "S"), (Reason.SharedSlot, "a", "S")
            }, first.Violations);
            CollectionAssert.AreEqual((Array)before, items);
            Array.Reverse(items);
            var second = Check(CargoFit.Feature.Pallets, "P", 201, 1000, Slots, items).Value;
            CollectionAssert.AreEqual(first.Violations, second.Violations);
            Assert.AreEqual(first.GrossG, second.GrossG);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Check(null, null, -1, 0, null, null);
            var missing = Check(CargoFit.Feature.None, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Value);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Value);
        }

        [Test]
        public void InvalidInputAndOverflow()
        {
            const CargoFit.Feature p = CargoFit.Feature.Pallets;
            var items = Load();
            Assert.Throws<ArgumentException>(() => Check(p, " ", 0, 1, Slots, items));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(p, "P", -1, 1, Slots, items));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(p, "P", 0, 0, Slots, items));
            Assert.Throws<ArgumentException>(() => Check(p, "P", 0, 1, new[] { Slots[0], Slots[0] }, items));
            Assert.Throws<ArgumentException>(() => Check(p, "P", 0, 1, new[] { Slots[0] }, items));
            Assert.Throws<ArgumentException>(() => Check(p, "P", 0, 1, Slots, new[] { items[0], items[0] }));
            Assert.Throws<OverflowException>(() => Check(p, "P", long.MaxValue, long.MaxValue, Slots, items));
            items[0].Kind = (Kind)99;
            Assert.Throws<ArgumentException>(() => Check(p, "P", 0, 1, Slots, items));
            items = Load();
            items[0].Mass = 0;
            Assert.Throws<ArgumentException>(() => Check(p, "P", 0, 1, Slots, items));
            items = Load();
            items[0].Thickness = 0;
            Assert.Throws<ArgumentException>(() => Check(p, "P", 0, 1, Slots, items));
        }
    }
}
