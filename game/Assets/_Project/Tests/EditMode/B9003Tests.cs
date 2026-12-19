using NUnit.Framework;
using static Game.Gameplay.GlazingRackBalance;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional package masses and limits in grams.
    public class B9003Tests
    {
        private static Package[] Sample() => new[]
        {
            new Package("Z", 5), new Package("A", 2),
            new Package("a", 4), new Package("B", 2)
        };

        [Test]
        public void CompatiblePreservesOrderAndRepeats()
        {
            var input = Sample();
            var first = Find(input, 12, 12, Feature.Pallets | Feature.Refrigeration);
            Assert.AreEqual(Status.Balanced, first.Status);
            Assert.AreEqual(2, first.Plan.Value.Cut);
            Assert.AreEqual(7L, first.Plan.Value.LeftG);
            Assert.AreEqual(6L, first.Plan.Value.RightG);
            Assert.AreEqual(1L, first.Plan.Value.DifferenceG);
            Assert.AreEqual(first, Find(input, 12, 12, Feature.Pallets | Feature.Refrigeration));
            Assert.AreEqual(Sample(), input);
        }

        [Test]
        public void OnlyCutReachesLeftLimit()
        {
            var result = Find(Sample(), 5, 9, Feature.Pallets);
            Assert.AreEqual(Status.Balanced, result.Status);
            Assert.AreEqual(1, result.Plan.Value.Cut);
            Assert.AreEqual(5L, result.Plan.Value.LeftG);
            Assert.AreEqual(8L, result.Plan.Value.RightG);
        }

        [Test]
        public void TiedCutsKeepEarlierPrefix()
        {
            var input = new[] { new Package("Z", 3), new Package("Y", 2), new Package("A", 3) };
            Assert.AreEqual(1, Find(input, 5, 5, Feature.Pallets).Plan.Value.Cut);
        }

        [Test]
        public void RightLimitCanForceLaterCut()
        {
            Assert.AreEqual(3, Find(Sample(), 12, 2, Feature.Pallets).Plan.Value.Cut);
        }

        [Test]
        public void MissingDeclaration()
        {
            Assert.AreEqual((Status.Unknown, (Plan?)null), Find(Sample(), 12, 12, null));
            Assert.AreEqual((Status.Unknown, (Plan?)null), Find(Sample(), 12, 12, (Feature)8));
        }

        [Test]
        public void MissingPallets()
        {
            Assert.AreEqual((Status.Incompatible, (Plan?)null), Find(Sample(), 12, 12, Feature.None));
        }

        [Test]
        public void NoLegalCut()
        {
            var expected = (Status.NoSolution, (Plan?)null);
            Assert.AreEqual(expected, Find(Sample(), 6, 7, Feature.Pallets));
            Assert.AreEqual(expected, Find(new[] { new Package("A", 2) }, 3, 3, Feature.Pallets));
        }

        [Test]
        public void InvalidDataHasNoPlan()
        {
            var invalid = (Status.InvalidInput, (Plan?)null);
            Assert.AreEqual(invalid, Find(null, 9, 9, Feature.Pallets));
            Assert.AreEqual(invalid, Find(new Package[0], 9, 9, Feature.Pallets));
            Assert.AreEqual(invalid, Find(Sample(), 0, 9, Feature.Pallets));
            Assert.AreEqual(invalid, Find(Sample(), 9, -1, Feature.Pallets));
            foreach (var bad in new[] { new Package(null, 1), new Package(" ", 1),
                new Package("Z", 2), new Package("X", 0), new Package("X", -1),
                new Package("X", long.MaxValue) })
            {
                var input = Sample();
                input[3] = bad;
                Assert.AreEqual(invalid, Find(input, 9, 9, Feature.Pallets));
            }
        }

        [Test]
        public void LargestValidTotal()
        {
            var input = new[] { new Package("A", long.MaxValue - 1), new Package("B", 1) };
            var result = Find(input, long.MaxValue, 1, Feature.Pallets);
            Assert.AreEqual(long.MaxValue - 2, result.Plan.Value.DifferenceG);
        }
    }
}
