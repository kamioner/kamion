using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ApiaryDrumLoad;

namespace Game.Tests
{
    // B-4202. All sample weights and limits are WORKING_VALUE.
    public sealed class B4202Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TwoSmallerDrumsBeatHeaviestWithoutChangingInput()
        {
            var drums = new[] { new Drum("C", 1, 5), new Drum("A", 2, 9), new Drum("B", 1, 5) };
            var original = (Drum[])drums.Clone();
            var load = Select(Pallets | CargoFit.Feature.Refrigeration, drums, 12, 2);
            Assert.AreEqual(Status.Loaded, load.State);
            Assert.AreEqual(10L, load.NetKg);
            Assert.AreEqual(12L, load.GrossKg);
            CollectionAssert.AreEqual(new[] { "B", "C" }, load.Ids);
            CollectionAssert.AreEqual(original, drums);
            CollectionAssert.AreEqual(new[] { "A" }, Select(Pallets, drums, 12, 1).Ids);
        }

        [Test]
        public void OrdinalTieAfterSharedPrefixAcrossDifferentWeightsAndCounts()
        {
            var drums = new[] { new Drum("a", 0, 4), new Drum("Z", 1, 4),
                new Drum("A", 0, 10), new Drum("b", 0, 8), new Drum("Y", 1, 4) };
            CollectionAssert.AreEqual(new[] { "A", "Y", "Z" }, Select(Pallets, drums, 20, 3).Ids);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Select(null, null, -1, -1).State);
            Assert.AreEqual(Status.Unknown, Select((CargoFit.Feature)8, null, -1, -1).State);
            Assert.AreEqual(Status.Incompatible, Select(CargoFit.Feature.None, null, -1, -1).State);
            Assert.AreEqual(Status.InvalidData, Select(Pallets, null, 1, 1).State);
        }

        [Test]
        public void InvalidDefinitionsEvenWhenTooHeavy()
        {
            var valid = new Drum("A", 1, 1);
            foreach (var bad in new[] { default(Drum), new Drum("", 1, 1), new Drum(" ", 1, 1),
                new Drum("A", 1, 2), new Drum("B", -1, 1), new Drum("B", 1, 0),
                new Drum("B", 1, -1), new Drum("B", long.MaxValue, 1) })
                Assert.AreEqual(Status.InvalidData, Select(Pallets, new[] { valid, bad }, 1, 1).State);
        }

        [Test]
        public void NegativeLimitsDifferFromNoLoad()
        {
            var drums = new[] { new Drum("A", 2, 3) };
            Assert.AreEqual(Status.InvalidData, Select(Pallets, drums, -1, 1).State);
            Assert.AreEqual(Status.InvalidData, Select(Pallets, drums, 5, -1).State);
            Assert.AreEqual(Status.NoSolution, Select(Pallets, drums, 5, 0).State);
            Assert.AreEqual(Status.NoSolution, Select(Pallets, drums, 0, 1).State);
            Assert.AreEqual(Status.NoSolution, Select(Pallets, drums, 4, 1).State);
            Assert.AreEqual(Status.NoSolution, Select(Pallets, new Drum[0], 5, 1).State);
        }

        [Test]
        public void CombinedWeightCannotWrapOrReuseADrum()
        {
            var drums = new[] { new Drum("A", 0, long.MaxValue), new Drum("a", 0, 1) };
            var load = Select(Pallets, drums, long.MaxValue, int.MaxValue);
            Assert.AreEqual(long.MaxValue, load.NetKg);
            CollectionAssert.AreEqual(new[] { "A" }, load.Ids);
            CollectionAssert.AreEqual(new[] { "a" }, Select(Pallets, drums, 2, 2).Ids);
        }
    }
}
