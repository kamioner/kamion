using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CableReelGrossLoad;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses, lengths and capacities.
    public class B3604Tests
    {
        private const CargoFit.Feature Declared = CargoFit.Feature.Pallets;

        private static void Expect(Result result, Outcome status, long? grams = null, int? index = null)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(grams, result.TotalGrams);
            Assert.AreEqual(index, result.FirstOverloadIndex);
        }

        [Test]
        public void PartialReelExactlyFits()
        {
            Expect(Check(Declared, new[] { new Pallet("Z", 20, 30, 5, 10) }, 100), Outcome.Fits, 100);
        }

        [Test]
        public void EmptyReturnCrossesLimitAndLaterPalletStillCounts()
        {
            var load = new[] {
                new Pallet("Z", 20, 30, 5, 10),
                new Pallet("A", 20, 30, 0, 10),
                new Pallet("a", 10, 10, 2, 5)
            };
            var original = (Pallet[])load.Clone();
            Expect(Check(Declared, load, 149), Outcome.OverCapacity, 180, 1);
            CollectionAssert.AreEqual(original, load);
        }

        [Test]
        public void FirstPalletCanExceedLimit()
        {
            Expect(Check(Declared, new[] { new Pallet("A", 20, 30, 0, 10) }, 0), Outcome.OverCapacity, 50, 0);
        }

        [Test]
        public void EmptyListFitsZeroCapacity()
        {
            Expect(Check(Declared, new Pallet[0], 0), Outcome.Fits, 0);
        }

        [Test]
        public void MissingDeclarationPrecedesValidation()
        {
            Expect(Check(null, null, -1), Outcome.Unknown);
        }

        [Test]
        public void MissingFeaturePrecedesValidation()
        {
            Expect(Check(CargoFit.Feature.None, null, -1), Outcome.Incompatible);
        }

        [Test]
        public void InvalidManifestOrCapacity()
        {
            Expect(Check(Declared, null, 0), Outcome.InvalidData);
            Expect(Check(Declared, new Pallet[0], -1), Outcome.InvalidData);
        }

        [Test]
        public void DuplicateAfterOverloadInvalidatesWholeResult()
        {
            var item = new Pallet("A", 1, 1, 0, 1);
            Expect(Check(Declared, new[] { item, item }, 1), Outcome.InvalidData);
        }

        [TestCase(null, 1, 1, 0, 1)]
        [TestCase("", 1, 1, 0, 1)]
        [TestCase(" ", 1, 1, 0, 1)]
        [TestCase("A", 0, 1, 0, 1)]
        [TestCase("A", 1, -1, 0, 1)]
        [TestCase("A", 1, 1, -1, 1)]
        [TestCase("A", 1, 1, 1, 0)]
        public void InvalidPallet(string id, int pallet, int reel, int meters, int rate)
        {
            Expect(Check(Declared, new[] { new Pallet(id, pallet, reel, meters, rate) }, 10), Outcome.InvalidData);
        }

        [Test]
        public void OverflowInProductOrSum()
        {
            var large = new Pallet("A", 1, 1, long.MaxValue - 2, 1);
            Expect(Check(Declared, new[] { large }, long.MaxValue), Outcome.Fits, long.MaxValue);
            Expect(Check(Declared, new[] { large, new Pallet("B", 1, 1, 0, 1) }, long.MaxValue), Outcome.InvalidData);
            Expect(Check(Declared, new[] { new Pallet("A", 1, 1, long.MaxValue, 2) }, 10), Outcome.InvalidData);
        }
    }
}
