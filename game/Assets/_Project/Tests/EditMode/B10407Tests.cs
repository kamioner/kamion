using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PetanqueScoreSlotPack;

namespace Game.Tests.EditMode
{
    public class B10407Tests
    {
        // WORKING_VALUE: fictional tournament equipment.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly Slot[] slots = { new Slot("s", 400, 10), new Slot("c", 100, 30) };
        readonly Placement board = new Placement("a", Kind.Scoreboard, "s", 400, 10, 800);
        readonly Placement chalk = new Placement("Z", Kind.ChalkCase, "c", 100, 30, 100);

        [Test]
        public void ExactLimits()
        {
            var result = Check(Pallets, "P", 100, 1000, slots, new[] { board, chalk });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(1000L, result.Pack.GrossMassG);
            Assert.IsTrue(result.Pack.Fits);
            Assert.AreEqual(0, result.Pack.Violations.Count);
        }

        [Test]
        public void ExtraGramOfTare()
        {
            var pack = Check(Pallets, "P", 101, 1000, slots, new[] { board, chalk }).Pack;
            Assert.IsFalse(pack.Fits);
            Assert.AreEqual(1001L, pack.GrossMassG);
            Assert.AreEqual(1, pack.Violations.Count);
            Assert.AreEqual((Fault.GrossMass, "P", (string)null, (string)null), pack.Violations[0]);
        }

        [Test]
        public void AllFaultsInOrdinalOrderWithoutMutation()
        {
            var large = new Placement("Z", Kind.ChalkCase, "s", 401, 11, 100);
            var input = new[] { board, large };
            var first = Check(Pallets, "P", 101, 1000, slots, input).Pack;
            Assert.AreEqual("a", input[0].ItemId);
            Assert.AreEqual("s", slots[0].Id);
            var again = Check(Pallets, "P", 101, 1000, slots, new[] { large, board }).Pack;
            CollectionAssert.AreEqual(new[]
            {
                (Fault.SharedSlot, "P", "s", "Z"),
                (Fault.Length, "P", "s", "Z"),
                (Fault.Thickness, "P", "s", "Z"),
                (Fault.SharedSlot, "P", "s", "a"),
                (Fault.GrossMass, "P", null, null)
            }, first.Violations);
            CollectionAssert.AreEqual(first.Violations, again.Violations);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Check(null, null, -1, 0, null, null);
            var blocked = Check(CargoFit.Feature.None, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Pack);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Pack);
        }

        [Test]
        public void InvalidData()
        {
            var input = new[] { board };
            Assert.Throws<ArgumentException>(() => Check(Pallets, " ", 0, 1, slots, input));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", -1, 1, slots, input));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", 0, 0, slots, input));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, "P", 0, 1, slots, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, new[] { slots[0], slots[0] }, input));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, new[] { new Slot("s", 0, 1) }, input));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, slots, new[] { board, board }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, new[] { slots[1] }, input));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, slots,
                new[] { new Placement("x", (Kind)99, "s", 1, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 1, slots,
                new[] { new Placement("x", Kind.Scoreboard, "s", 1, 1, 0) }));
        }

        [Test]
        public void CheckedGrossMass()
        {
            Assert.Throws<OverflowException>(() => Check(Pallets, "P", long.MaxValue, long.MaxValue,
                slots, new[] { board }));
        }
    }
}
