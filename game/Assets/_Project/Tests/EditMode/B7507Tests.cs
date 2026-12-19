using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ClockDialAccess;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes.
    public class B7507Tests
    {
        [TestCase(0, 10, 10)]
        [TestCase(12, 8, 12)]
        [TestCase(12, 9, 40)]
        [TestCase(25, 10, 40)]
        [TestCase(40, 10, 40)]
        [TestCase(41, 10, -1)]
        [TestCase(50, 1, -1)]
        public void EarliestContinuousSlot(int arrival, int duration, int expected)
        {
            var blocks = new[] { new Block("z", 30, 40), new Block("a", 20, 35),
                new Block("A", 20, 22), new Block("b", 50, 60) };
            var original = (Block[])blocks.Clone();
            var result = Find(Pallets | Refrigeration, 10, 50, arrival, duration, blocks);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(expected < 0 ? Outcome.NoSlot : Outcome.Scheduled, result.Status);
            if (expected < 0) Assert.IsNull(result.Slot);
            else Assert.AreEqual(((long)expected, (long)expected + duration), result.Slot);
            Assert.AreEqual(result, Find(Pallets | Refrigeration, 10, 50, arrival, duration, blocks));
            CollectionAssert.AreEqual(original, blocks);
        }

        [Test]
        public void TouchingBlocksClipBothEdges()
        {
            var blocks = new[] { new Block("a", 0, 12), new Block("b", 12, 20),
                new Block("c", 30, 60) };
            Assert.AreEqual((20L, 30L), Find(Pallets, 10, 50, 0, 10, blocks).Slot);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 10, 50, 0, 11, blocks).Status);
        }

        [Test]
        public void CapacityBeforeAddition()
        {
            const long end = long.MaxValue;
            var empty = new Block[0];
            Assert.AreEqual((end - 1, end), Find(Pallets, 0, end, end - 1, 1, empty).Slot);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, end, end - 1, 2, empty).Status);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        public void FitFirst(int? flags, CargoFit.Verdict expected)
        {
            var result = Find((CargoFit.Feature?)flags, -1, 0, -1, 0, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Slot);
        }

        [TestCase(-1, 50, 0, 1)]
        [TestCase(10, 10, 0, 1)]
        [TestCase(10, 50, -1, 1)]
        [TestCase(10, 50, 0, 0)]
        public void InvalidTimes(int open, int close, int arrival, int duration)
        {
            var result = Find(Pallets, open, close, arrival, duration, new Block[0]);
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.IsNull(result.Slot);
        }

        [TestCase(null, 60, 70)]
        [TestCase(" ", 60, 70)]
        [TestCase("a", 60, 70)]
        [TestCase("b", -1, 2)]
        [TestCase("b", 60, 60)]
        [TestCase("b", 70, 60)]
        public void ValidateEvenAfterFreeGap(string id, int start, int end)
        {
            var blocks = new[] { new Block("a", 20, 30), new Block(id, start, end) };
            var result = Find(Pallets, 10, 50, 0, 1, blocks);
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.IsNull(result.Slot);
        }

        [Test]
        public void MissingListIsInvalid()
        {
            Assert.AreEqual(Outcome.InvalidInput, Find(Pallets, 10, 50, 0, 1, null).Status);
        }
    }
}
