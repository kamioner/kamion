using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.IcefishTackleSlots;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional dimensions and masses.
    public class B10807Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static Slot[] Slots() => new[] { new Slot("1", 200, 100), new Slot("2", 150, 90) };
        static Box[] Boxes() => new[] {
            new Box("a", "1", 200, 100, 400, 20),
            new Box("Z", "2", 140, 80, 500, 30)
        };

        [Test]
        public void ExactLimitFits()
        {
            var check = Check(Pallets, "P", 50, 1000, Slots(), Boxes());
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            Assert.AreEqual(1000L, check.Result.GrossG);
            Assert.IsTrue(check.Result.Fits);
            Assert.IsEmpty(check.Result.Violations);
        }

        [Test]
        public void PalletTareAloneCrossesLimit()
        {
            Assert.IsTrue(Check(Pallets, "P", 0, 999, Slots(), Boxes()).Result.Fits);
            var result = Check(Pallets, "P", 50, 999, Slots(), Boxes()).Result;
            Assert.IsFalse(result.Fits);
            Assert.AreEqual(1000L, result.GrossG);
            Assert.AreEqual(1, result.Violations.Count);
            Assert.AreEqual(("P", (string)null, (string)null, Violation.GrossMass), result.Violations[0]);
        }

        [Test]
        public void AllConflictsRepeatInOrdinalOrder()
        {
            var boxes = Boxes();
            boxes[1] = new Box("Z", "1", 201, 101, 500, 30);
            var slots = Slots();
            var first = Check(Pallets, "P", 50, 999, slots, boxes).Result;
            CollectionAssert.AreEqual(new[] {
                ("P", "1", "Z", Violation.SharedSlot),
                ("P", "1", "Z", Violation.Length),
                ("P", "1", "Z", Violation.Width),
                ("P", "1", "a", Violation.SharedSlot),
                ("P", (string)null, (string)null, Violation.GrossMass)
            }, first.Violations);
            Assert.AreEqual("a", boxes[0].Id);
            CollectionAssert.AreEqual(Slots(), slots);
            CollectionAssert.AreEqual(first.Violations, Check(Pallets, "P", 50, 999, slots, boxes).Result.Violations);
            Array.Reverse(boxes);
            CollectionAssert.AreEqual(first.Violations, Check(Pallets, "P", 50, 999, slots, boxes).Result.Violations);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Check(null, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var missing = Check(CargoFit.Feature.None, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Result);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var box = Boxes()[0];
            var slot = Slots()[0];
            Assert.Throws<ArgumentException>(() => Check(Pallets, " ", 0, 1, Slots(), Boxes()));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, new[] { slot, slot }, Boxes()));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, Slots(), new[] { box, box }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, new[] { slot }, Boxes()));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, Slots(), new[] { new Box("b", "1", 0, 1, 1, 0) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, Slots(), new[] { new Box("b", "1", 1, 1, 1, -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", 0, 0, Slots(), Boxes()));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, "P", 0, 1, null, Boxes()));
        }

        [Test]
        public void GrossCannotWrap()
        {
            Assert.Throws<OverflowException>(() => Check(Pallets, "P", long.MaxValue - 949, long.MaxValue, Slots(), Boxes()));
        }
    }
}
