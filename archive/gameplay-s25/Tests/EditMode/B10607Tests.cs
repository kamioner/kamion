using System;
using NUnit.Framework;
using Game.Gameplay;
using Pack = Game.Gameplay.SquashRacketSlotPack;
using V = Game.Gameplay.SquashRacketSlotPack.Violation;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional crate and rackets.
    public class B10607Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static (string, int, int)[] Slots => new[] { ("A", 680, 210), ("B", 660, 200) };
        private static (string, string, int, int, long)[] Pair =>
            new[] { ("r", "B", 660, 200, 150L), ("Z", "A", 670, 205, 140L) };

        [Test]
        public void ExactLimit()
        {
            var result = Pack.Check(Pallets, "C", 100, 390, Slots, Pair);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(390L, result.Packing.GrossG);
            Assert.IsTrue(result.Packing.Fits);
            Assert.AreEqual(0, result.Packing.Violations.Count);
        }

        [Test]
        public void TareAlonePushesGrossOverLimit()
        {
            Assert.IsTrue(Pack.Check(Pallets, "C", 0, 389, Slots, Pair).Packing.Fits);
            var result = Pack.Check(Pallets, "C", 100, 389, Slots, Pair).Packing;
            Assert.IsFalse(result.Fits);
            Assert.AreEqual(390L, result.GrossG);
            CollectionAssert.AreEqual(new[] { ("C", (string)null, V.GrossMass) }, result.Violations);
        }

        [Test]
        public void AllIssuesInOrdinalOrderWithoutMutation()
        {
            var rows = new[] { ("r", "B", 661, 201, 150L), ("Z", "B", 660, 201, 140L) };
            var original = (Array)rows.Clone();
            var slots = Slots;
            var first = Pack.Check(Pallets, "C", 100, 380, slots, rows).Packing;
            CollectionAssert.AreEqual(new[] {
                ("C", (string)null, V.GrossMass), ("Z", "B", V.SharedSlot),
                ("Z", "B", V.HeadWidth), ("r", "B", V.SharedSlot),
                ("r", "B", V.Length), ("r", "B", V.HeadWidth)
            }, first.Violations);
            CollectionAssert.AreEqual(original, rows);
            CollectionAssert.AreEqual(Slots, slots);
            Array.Reverse(rows);
            CollectionAssert.AreEqual(first.Violations,
                Pack.Check(Pallets, "C", 100, 380, slots, rows).Packing.Violations);
        }

        [Test]
        public void GatePrecedesDataValidation()
        {
            var unknown = Pack.Check(null, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Packing);
            var denied = Pack.Check(CargoFit.Feature.None, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Status);
            Assert.IsNull(denied.Packing);
        }

        [Test]
        public void RejectsBadIdsAndReferences()
        {
            Assert.Throws<ArgumentException>(() => Pack.Check(Pallets, " ", 0, 1, Slots, Pair));
            Assert.Throws<ArgumentException>(() => Pack.Check(Pallets, "C", 0, 1,
                new[] { Slots[0], Slots[0] }, Pair));
            Assert.Throws<ArgumentException>(() => Pack.Check(Pallets, "C", 0, 1,
                Slots, new[] { Pair[0], Pair[0] }));
            Assert.Throws<ArgumentException>(() => Pack.Check(Pallets, "C", 0, 1,
                new[] { Slots[0] }, Pair));
        }

        [Test]
        public void RejectsBadRangesAndOverflow()
        {
            Assert.Throws<ArgumentNullException>(() => Pack.Check(Pallets, "C", 0, 1, Slots, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack.Check(Pallets, "C", -1, 1, Slots, Pair));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack.Check(Pallets, "C", 0, 0, Slots, Pair));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack.Check(Pallets, "C", 0, 1,
                new[] { ("A", 1, 0) }, Pair));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack.Check(Pallets, "C", 0, 1,
                Slots, new[] { ("r", "B", 1, 1, 0L) }));
            Assert.Throws<OverflowException>(() => Pack.Check(Pallets, "C", long.MaxValue, 1, Slots, Pair));
        }
    }
}
