using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BerryPrecoolSlot;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic simulation minutes.
    public sealed class B8203Tests
    {
        private const Feature Ready = Feature.Pallets | Feature.Refrigeration;
        private static readonly Interval Window = new Interval(10, 100);
        private static readonly Block[] Empty = Array.Empty<Block>();

        [Test]
        public void LatestGapEndsAtDepartureAcrossMidnight()
        {
            var result = Find(Ready | Feature.LooseBulk, new Interval(1400, 1500),
                1450, 20, new[] { new Block("later", 1450, 1510) });
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual(1430L, result.Slot.Value.FromMinute);
            Assert.AreEqual(1450L, result.Slot.Value.ToMinute);
            Assert.AreEqual(0, result.Missing.Count);
        }

        [Test]
        public void OverlapsAndTiesAreRepeatableWithoutReordering()
        {
            var blocks = new[] { new Block("z", 40, 70), new Block("a", 65, 110),
                new Block("A", 60, 110), new Block("b", 50, 55) };
            var original = (Block[])blocks.Clone();
            var first = Find(Ready, Window, 100, 15, blocks);
            Assert.AreEqual(25L, first.Slot.Value.FromMinute);
            Assert.AreEqual(40L, first.Slot.Value.ToMinute);
            Assert.AreEqual(first.Slot, Find(Ready, Window, 100, 15, blocks).Slot);
            for (int i = 0; i < blocks.Length; i++)
                Assert.AreEqual(original[i], blocks[i]);
            Array.Reverse(blocks);
            Assert.AreEqual(first.Slot, Find(Ready, Window, 100, 15, blocks).Slot);
        }

        [Test]
        public void ExactGapTouchesBothBlocks()
        {
            var result = Find(Ready, Window, 120, 20,
                new[] { new Block("one", 0, 60), new Block("two", 80, 95) });
            Assert.AreEqual(60L, result.Slot.Value.FromMinute);
            Assert.AreEqual(80L, result.Slot.Value.ToMinute);
        }

        [Test]
        public void ShortGapsCannotBeAdded()
        {
            var result = Find(Ready, Window, 100, 21,
                new[] { new Block("x", 30, 45), new Block("y", 65, 80) });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Slot);
        }

        [Test]
        public void WindowLimitsAndOverflow()
        {
            Assert.AreEqual(Outcome.Infeasible, Find(Ready, Window, 9, 1, Empty).Status);
            Assert.AreEqual(100L, Find(Ready, Window, 101, 90, Empty).Slot.Value.ToMinute);
            var last = new Interval(long.MaxValue - 1, long.MaxValue);
            Assert.AreEqual(last, Find(Ready, last, long.MaxValue, 1, Empty).Slot);
            Assert.AreEqual(Outcome.InvalidInput, Find(Ready, last, long.MaxValue, 2, Empty).Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Find(null, default, -1, 0, null);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.IsNull(unknown.Slot);
            Assert.AreEqual(Outcome.Unknown, Find((Feature)8, Window, 100, 1, Empty).Status);
            var incompatible = Find(Feature.Pallets, default, -1, 0, null);
            Assert.AreEqual(Outcome.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Slot);
            Assert.AreEqual(Feature.Refrigeration, incompatible.Missing[0]);
            Assert.AreEqual(Feature.Pallets, Find(Feature.Refrigeration, Window, 100, 1, Empty).Missing[0]);
        }

        [Test]
        public void InvalidRangesAndDefinitionsEvenOutsideWindow()
        {
            Assert.AreEqual(Outcome.InvalidInput, Find(Ready, default, 100, 1, Empty).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Ready, Window, -1, 1, Empty).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Ready, Window, 100, 0, Empty).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Ready, Window, 100, -1, Empty).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Ready, Window, 100, 1, null).Status);
            foreach (var block in new[] { new Block(null, 1, 2), new Block(" ", 1, 2),
                new Block(" a", 1, 2), new Block("a\tb", 1, 2), new Block("a", -1, 2),
                new Block("a", 2, 2), new Block("a", 2, 1), new Block("dup", 1, 2) })
            {
                var result = Find(Ready, Window, 100, 1, new[] { new Block("dup", 110, 120), block });
                Assert.AreEqual(Outcome.InvalidInput, result.Status);
                Assert.IsNull(result.Slot);
            }
        }
    }
}
