using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CableReelPairMatch;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic routes, reel lengths and IDs.
    public class B3603Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Reel R(string id, int metres, string batch = "P", string type = "T")
            => new Reel(id, type, batch, metres);

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Find(null, 0, null).State);
            Assert.AreEqual(Status.Unknown, Find((CargoFit.Feature)8, 0, null).State);
            Assert.AreEqual(Status.Incompatible, Find(CargoFit.Feature.None, 0, null).State);
            Assert.AreEqual(Status.InvalidData, Find(Pallets, 0, null).State);
        }

        [Test]
        public void PerfectLengthsCannotCrossBatchesOrTypes()
        {
            var reels = new[] { R("A", 100), R("B", 100, "p"), R("C", 100, "P", "t") };
            var result = Find(Pallets, 100, reels);
            Assert.AreEqual(Status.NoMatch, result.State);
            Assert.IsNull(result.FirstId);
            Assert.IsNull(result.SecondId);
        }

        [Test]
        public void RequiresTwoIndividuallySufficientReels()
        {
            Assert.AreEqual(Status.NoMatch, Find(Pallets, 100, new Reel[0]).State);
            Assert.AreEqual(Status.NoMatch, Find(Pallets, 100, new[] { R("A", 101), R("B", 99) }).State);
        }

        [Test]
        public void GapBeatsSurplusThenSmallerSurplusWins()
        {
            var reels = new[] { R("A", 130), R("Z", 120), R("B", 130), R("C", 100),
                R("Y", 120), R("D", 101) };
            var result = Find(Pallets | CargoFit.Feature.Refrigeration, 100, reels);
            Assert.AreEqual(Status.Matched, result.State);
            Assert.AreEqual("Y", result.FirstId);
            Assert.AreEqual("Z", result.SecondId);
            Assert.AreEqual(0, result.DifferenceM);
            Assert.AreEqual(40L, result.TotalSurplusM);
            Assert.AreEqual("A", reels[0].Id);
            Assert.AreEqual("D", reels[5].Id);
        }

        [Test]
        public void EqualLengthsUseBothOrdinalIdsRegardlessOfInputOrder()
        {
            var reels = new[] { R("a", 100), R("Z", 100), R("A", 100), R("B", 100, "Q"), R("C", 100, "Q") };
            for (int i = 0; i < 2; i++)
            {
                var result = Find(Pallets, 100, reels);
                Assert.AreEqual("A", result.FirstId);
                Assert.AreEqual("Z", result.SecondId);
                Assert.AreEqual(0L, result.TotalSurplusM);
                System.Array.Reverse(reels);
            }
        }

        [Test]
        public void IdOrderIsIndependentOfLengthOrder()
        {
            var result = Find(Pallets, 100, new[] { R("Z", 100), R("A", 103) });
            Assert.AreEqual("A", result.FirstId);
            Assert.AreEqual("Z", result.SecondId);
            Assert.AreEqual(3, result.DifferenceM);
            Assert.AreEqual(3L, result.TotalSurplusM);
        }

        [Test]
        public void RejectsInvalidDataEvenOutsideEligiblePairs()
        {
            Assert.AreEqual(Status.InvalidData, Find(Pallets, 1, null).State);
            Assert.AreEqual(Status.InvalidData, Find(Pallets, 0, new Reel[0]).State);
            Assert.AreEqual(Status.InvalidData, Find(Pallets, -1, new Reel[0]).State);
            foreach (var bad in new[] { R(null, 1), R(" ", 1), R("C", 1, ""), R("C", 1, "P", null),
                R("C", 0), R("C", -1), R("A", 1, "Q") })
            {
                var reels = new[] { R("A", 100), R("B", 100), bad };
                Assert.AreEqual(Status.InvalidData, Find(Pallets, 100, reels).State);
            }
        }

        [Test]
        public void FullIntRangeUsesWideSurplus()
        {
            var reels = new[] { R("A", int.MaxValue), R("B", int.MaxValue) };
            Assert.AreEqual(4294967292L, Find(Pallets, 1, reels).TotalSurplusM);
            Assert.AreEqual(0L, Find(Pallets, int.MaxValue, reels).TotalSurplusM);
        }
    }
}
