using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.NewsprintPalletMass;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample weights, limits and copy counts.
    public class B4006Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ExactLimitIncludesTareAndOneBandPerBundle()
        {
            var result = Plan(Pallets, new[] { new Bundle("Z", 2), new Bundle("A", 3) },
                100, 5, 50, 560);
            Assert.AreEqual(Decision.Planned, result.Status);
            Assert.AreEqual(2, result.LoadedCount);
            Assert.AreEqual(560L, result.GrossGrams);
            Assert.IsNull(result.FirstDeferredId);
        }

        [Test]
        public void StopsBeforeHeavyBundleEvenIfLaterBundleFits()
        {
            var input = new[] { new Bundle("Z", 2), new Bundle("B", 3), new Bundle("A", 1) };
            var result = Plan(Pallets, input, 100, 5, 50, 559);
            Assert.AreEqual(Decision.Planned, result.Status);
            Assert.AreEqual(1, result.LoadedCount);
            Assert.AreEqual(255L, result.GrossGrams);
            Assert.AreEqual("B", result.FirstDeferredId);
            Assert.AreEqual("Z", input[0].Id);
        }

        [Test]
        public void TareOverLimitIsInfeasibleEvenWithoutBundles()
        {
            var result = Plan(Pallets, new Bundle[0], 100, 5, 50, 49);
            Assert.AreEqual(Decision.Infeasible, result.Status);
            Assert.AreEqual(0, result.LoadedCount);
            Assert.AreEqual(50L, result.GrossGrams);
        }

        [Test]
        public void EmptyPalletCanReachLimit()
        {
            Assert.AreEqual(Decision.Planned, Plan(Pallets, new Bundle[0], 1, 0, 50, 50).Status);
        }

        [Test]
        public void AddingFirstBundleWouldOverflow()
        {
            var result = Plan(Pallets, new[] { new Bundle("A", 1) }, 1, 0, long.MaxValue, long.MaxValue);
            Assert.AreEqual(Decision.Infeasible, result.Status);
            Assert.AreEqual("A", result.FirstDeferredId);
            Assert.AreEqual(0, result.LoadedCount);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Decision.Unknown, Plan(null, null, 0, 0, 0, 0).Status);
            Assert.AreEqual(Decision.Incompatible, Plan(CargoFit.Feature.None, null, 0, 0, 0, 0).Status);
            Assert.AreEqual(Decision.InvalidData, Plan(Pallets, null, 0, 0, 0, 0).Status);
        }

        [Test]
        public void RejectsInvalidTailAndOverflow()
        {
            var first = new Bundle("B", 1);
            foreach (var bad in new[] { new Bundle(" ", 1), first, new Bundle("C", 0),
                         new Bundle("D", long.MaxValue), new Bundle("E", long.MaxValue / 2) })
                Assert.AreEqual(Decision.InvalidData, Plan(Pallets, new[] { first, bad }, 2, 2, 0, 1).Status);
        }

        [Test]
        public void RejectsInvalidWeights()
        {
            var input = new[] { new Bundle("A", 1) };
            Assert.AreEqual(Decision.InvalidData, Plan(Pallets, input, 0, 0, 0, 1).Status);
            Assert.AreEqual(Decision.InvalidData, Plan(Pallets, input, 1, -1, 0, 1).Status);
            Assert.AreEqual(Decision.InvalidData, Plan(Pallets, input, 1, 0, -1, 1).Status);
            Assert.AreEqual(Decision.InvalidData, Plan(Pallets, input, 1, 0, 0, -1).Status);
        }
    }
}
