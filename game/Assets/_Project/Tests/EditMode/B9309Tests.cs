using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RegattaDockGap;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional regatta schedule in simulation minutes.
    public class B9309Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Block[] Empty = Array.Empty<Block>();

        [Test]
        public void MergesOverlapsAndKeepsInputOrder()
        {
            var blocks = new[] { new Block("B", 15, 25), new Block("A", 8, 18),
                new Block("C", 15, 16), new Block("D", 36, 40) };
            var original = (Block[])blocks.Clone();
            var result = Find(Pallets, 10, 50, 10, blocks);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Scheduled, result.State);
            Assert.AreEqual((25L, 35L, 15L), result.Window);
            Assert.AreEqual(result, Find(Pallets, 10, 50, 10, blocks));
            CollectionAssert.AreEqual(original, blocks);
        }

        [Test]
        public void EndsAtFirstBlock()
        {
            Assert.AreEqual((10L, 20L, 0L),
                Find(Pallets, 10, 30, 10, new[] { new Block("A", 20, 30) }).Window);
        }

        [Test]
        public void SkipsShortGapAndEndsAtClosing()
        {
            var blocks = new[] { new Block("A", 14, 17), new Block("a", 17, 20) };
            Assert.AreEqual((20L, 25L, 10L), Find(Pallets, 10, 25, 5, blocks).Window);
        }

        [Test]
        public void CannotSplitUnloading()
        {
            var result = Find(Pallets, 0, 10, 6, new[] { new Block("A", 4, 6) });
            Assert.AreEqual(Status.NoWindow, result.State);
            Assert.IsNull(result.Window);
            Assert.AreEqual(Status.NoWindow, Find(Pallets, 11, 10, 1, Empty).State);
        }

        [Test]
        public void AvoidsOverflow()
        {
            const long end = long.MaxValue;
            Assert.AreEqual((end - 1, end, 0L), Find(Pallets, end - 1, end, 1, Empty).Window);
            Assert.AreEqual(Status.NoWindow, Find(Pallets, end - 1, end, 2, Empty).State);
        }

        [Test]
        public void RejectsInvalidScheduleIncludingLateBlocks()
        {
            Assert.AreEqual(Status.InvalidData, Find(Pallets, -1, 10, 1, Empty).State);
            Assert.AreEqual(Status.InvalidData, Find(Pallets, 0, -1, 1, Empty).State);
            Assert.AreEqual(Status.InvalidData, Find(Pallets, 0, 10, 0, Empty).State);
            Assert.AreEqual(Status.InvalidData, Find(Pallets, 0, 10, 1, null).State);
            foreach (var bad in new[] { new Block(" ", 1, 2), new Block("B", -1, 2),
                new Block("B", 12, 12), new Block("B", 14, 13), new Block("A", 15, 16) })
            {
                var result = Find(Pallets, 0, 10, 1, new[] { new Block("A", 5, 6), bad });
                Assert.AreEqual(Status.InvalidData, result.State);
                Assert.IsNull(result.Window);
            }
        }

        [Test]
        public void ChecksCargoBeforeSchedule()
        {
            var unknown = Find(null, 0, 10, 1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Status.CargoRejected, unknown.State);
            Assert.IsNull(unknown.Window);
            var missing = Find(CargoFit.Feature.None, 0, 10, 1, Empty);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.AreEqual(Status.CargoRejected, missing.State);
            Assert.IsNull(missing.Window);
        }
    }
}
