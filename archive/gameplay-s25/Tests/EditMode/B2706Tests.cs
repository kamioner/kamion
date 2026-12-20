using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.GrainHatches;

namespace Game.Tests.EditMode
{
    public class B2706Tests
    {
        // WORKING_VALUE: synthetic orders, varieties and limits in kg.
        static void Verify(Feature? declared, long kg, Hatch[] hatches, Outcome expected,
            long? remainder, params long[] additions)
        {
            var result = Split(declared, "A", kg, hatches);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(remainder, result.RemainingKg);
            CollectionAssert.AreEqual(additions, result.AddedKg);
        }

        [Test]
        public void DeclarationGatesCalculation()
        {
            Verify(null, 10, null, Outcome.Unknown, null);
            Verify(Feature.None, 10, null, Outcome.Incompatible, null);
            Verify(Feature.LooseBulk, 10, null, Outcome.InvalidInput, null);
        }

        [Test]
        public void SealedEmptyHatchCannotTakeRemainder()
        {
            Verify(Feature.LooseBulk, 80, new[] {
                new Hatch(100, 70, "A"), new Hatch(100, sealedHatch: true)
            }, Outcome.Partial, 50, 30, 0);
        }

        [Test]
        public void FillsInOrderSkippingForeignVariety()
        {
            Verify(Feature.LooseBulk, 90, new[] {
                new Hatch(100, 70, "A"), new Hatch(100, 1, "a"), new Hatch(80), new Hatch(40)
            }, Outcome.Complete, 0, 30, 0, 60, 0);
        }

        [Test]
        public void FullHatchLeavesWholeOrder()
        {
            Verify(Feature.LooseBulk, 10, new[] { new Hatch(10, 10, "A") },
                Outcome.NoSolution, 10, 0);
        }

        [Test]
        public void InvalidDataReturnsNoPlan()
        {
            Verify(Feature.LooseBulk, 10, new[] { new Hatch(10), new Hatch(5, 6, "A") },
                Outcome.InvalidInput, null);
            Verify(Feature.LooseBulk, 0, new[] { new Hatch(10) }, Outcome.InvalidInput, null);
            Verify(Feature.LooseBulk, 10, new[] { new Hatch(10, 1) }, Outcome.InvalidInput, null);
        }

        [Test]
        public void CombinedLimitsCanExceedLongRange()
        {
            Verify(Feature.LooseBulk, long.MaxValue, new[] {
                new Hatch(long.MaxValue, 1, "A"), new Hatch(long.MaxValue)
            }, Outcome.Complete, 0, long.MaxValue - 1, 1);
        }
    }
}
