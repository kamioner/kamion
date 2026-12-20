using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BrassPercussionSlots;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional dimensions in mm and masses in g.
    public class B10907Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly (string Id, int Diameter, int Height)[] Slots =
            { ("B", 500, 300), ("S", 350, 150), ("C", 400, 50) };

        private static (string Id, Kind Type, int Diameter, int Height, long Mass, string Slot)[] Load() =>
            new[] { ("z", Kind.Drum, 500, 300, 5000L, "B"),
                    ("a", Kind.Snare, 350, 150, 3000L, "S"),
                    ("Z", Kind.Cymbal, 400, 50, 2000L, "C") };

        [Test]
        public void ExactLimitsFit()
        {
            var check = Check(Pallets, "P", 500, 10500, Slots, Load());
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            Assert.AreEqual("P", check.Result.PalletId);
            Assert.AreEqual(10500L, check.Result.GrossG);
            Assert.AreEqual(true, check.Result.Feasible);
            Assert.AreEqual(0, check.Result.Violations.Count);
        }

        [Test]
        public void TareAloneCrossesLimit()
        {
            var before = Check(Pallets, "P", 0, 10000, Slots, Load()).Result;
            Assert.AreEqual(10000L, before.GrossG);
            Assert.AreEqual(true, before.Feasible);
            var after = Check(Pallets, "P", 1, 10000, Slots, Load()).Result;
            Assert.AreEqual(10001L, after.GrossG);
            Assert.AreEqual(false, after.Feasible);
            Assert.AreEqual("P", after.PalletId);
            Assert.AreEqual(1, after.Violations.Count);
            Assert.AreEqual(((string)null, (string)null, Reason.GrossMass), after.Violations[0]);
        }

        [Test]
        public void AllViolationsRepeatInOrdinalOrderWithoutMutation()
        {
            var items = Load();
            items[0].Slot = "S";
            items[2].Height++;
            var original = items.Clone() as (string, Kind, int, int, long, string)[];
            var slots = ((string, int, int)[])Slots.Clone();
            var first = Check(Pallets, "P", 1, 10000, slots, items).Result;
            CollectionAssert.AreEqual(original, items);
            CollectionAssert.AreEqual(Slots, slots);
            Assert.AreEqual(6, first.Violations.Count);
            Assert.AreEqual(("Z", "C", Reason.Height), first.Violations[0]);
            Assert.AreEqual(("a", "S", Reason.SharedSlot), first.Violations[1]);
            Assert.AreEqual(("z", "S", Reason.SharedSlot), first.Violations[2]);
            Assert.AreEqual(("z", "S", Reason.Diameter), first.Violations[3]);
            Assert.AreEqual(("z", "S", Reason.Height), first.Violations[4]);
            Assert.AreEqual(Reason.GrossMass, first.Violations[5].Cause);
            Array.Reverse(items);
            Array.Reverse(slots);
            var second = Check(Pallets, "P", 1, 10000, slots, items).Result;
            CollectionAssert.AreEqual(first.Violations, second.Violations);
            Assert.AreEqual(first.GrossG, second.GrossG);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Check(null, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var blocked = Check(CargoFit.Feature.None, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsBadData()
        {
            var items = Load();
            Assert.Throws<ArgumentException>(() => Check(Pallets, " ", 0, 1, Slots, items));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", -1, 1, Slots, items));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", 0, 0, Slots, items));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, "P", 0, 1, null, items));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, "P", 0, 1, Slots, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, new[] { Slots[0], Slots[0] }, items));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, new[] { ("B", 0, 1) }, items));
            items[0].Slot = "b";
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, Slots, items));
            items[0] = items[1];
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, Slots, items));
            items[0] = ("x", (Kind)99, 1, 1, 1, "B");
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, Slots, items));
            items[0] = ("x", Kind.Drum, 1, 1, 0, "B");
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, Slots, items));
        }

        [Test]
        public void NoWraparound()
        {
            Assert.AreEqual(long.MaxValue, Check(Pallets, "P", long.MaxValue - 10000, long.MaxValue, Slots, Load()).Result.GrossG);
            Assert.Throws<OverflowException>(() => Check(Pallets, "P", long.MaxValue - 9999, long.MaxValue, Slots, Load()));
        }
    }
}
