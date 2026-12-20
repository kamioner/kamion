using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlazingRackBay;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional game fixtures in mm.
    public class B9005Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void FirstGapIsRepeatableAndInputIsUnchanged()
        {
            var blocks = new[] { new Block("B", 600, 700), new Block("A", 100, 200) };
            var copy = (Block[])blocks.Clone();
            var result = Find(1200, 200, 50, blocks, Pallets | Feature.Refrigeration);
            Assert.AreEqual(Status.Placed, result.Status);
            Assert.AreEqual((250, 450), result.Plan);
            Assert.AreEqual(result, Find(1200, 200, 50, blocks, Pallets | Feature.Refrigeration));
            Assert.AreEqual(copy, blocks);
        }

        [Test]
        public void OverlapLeavesExactTailIncludingBothMargins()
        {
            var blocks = new[] { new Block("B", 200, 600), new Block("A", 0, 400) };
            Assert.AreEqual((650, 950), Find(1000, 300, 50, blocks, Pallets).Plan);
            var shortByOne = Find(999, 300, 50, blocks, Pallets);
            Assert.AreEqual(Status.NoSpace, shortByOne.Status);
            Assert.IsNull(shortByOne.Plan);
        }

        [Test]
        public void NestedAndTouchingBlocksCannotCreateFalseGap()
        {
            var blocks = new[] { new Block("A", 0, 500), new Block("a", 0, 100),
                new Block("B", 500, 600) };
            Assert.AreEqual((600, 800), Find(800, 200, 0, blocks, Pallets).Plan);
        }

        [Test]
        public void LeadingGapIncludesPlatformMargin()
        {
            Assert.AreEqual((10, 90), Find(200, 80, 10, new[] { new Block("A", 100, 200) }, Pallets).Plan);
        }

        [Test]
        public void MissingOrUnsupportedDeclarationHasNoPlan()
        {
            var empty = Array.Empty<Block>();
            var unknown = Find(100, 80, 10, empty, null);
            Assert.AreEqual(Status.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(Status.Unknown, Find(100, 80, 10, empty, (Feature)8).Status);
            var incompatible = Find(100, 80, 10, empty, Feature.None);
            Assert.AreEqual(Status.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
            Assert.AreEqual((10, 90), Find(100, 80, 10, empty, Pallets).Plan);
        }

        [Test]
        public void InvalidDimensionsOrBlocksRejectWholeInput()
        {
            var empty = Array.Empty<Block>();
            Assert.AreEqual(Status.InvalidInput, Find(0, 1, 0, empty, Pallets).Status);
            Assert.AreEqual(Status.InvalidInput, Find(100, 0, 0, empty, Pallets).Status);
            Assert.AreEqual(Status.InvalidInput, Find(100, 1, -1, empty, Pallets).Status);
            Assert.AreEqual(Status.InvalidInput, Find(100, 1, 0, null, Pallets).Status);
            foreach (var bad in new[] { new Block("A", 90, 91), new Block(" ", 1, 2),
                new Block(null, 1, 2), new Block("B", -1, 1), new Block("B", 1, 1),
                new Block("B", 2, 1), new Block("B", 99, 101) })
            {
                var result = Find(100, 1, 0, new[] { new Block("A", 50, 60), bad }, Pallets);
                Assert.AreEqual(Status.InvalidInput, result.Status);
                Assert.IsNull(result.Plan);
            }
        }

        [Test]
        public void LargeLengthsDoNotWrap()
        {
            const int max = int.MaxValue;
            Assert.AreEqual(Status.NoSpace, Find(max, max, max, Array.Empty<Block>(), Pallets).Status);
            Assert.AreEqual((max - 1, max), Find(max, 1, 0, new[] { new Block("A", 0, max - 1) }, Pallets).Plan);
        }
    }
}
