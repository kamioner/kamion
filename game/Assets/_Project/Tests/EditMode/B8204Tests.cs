using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BerryBatchSplit;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    public sealed class B8204Tests
    {
        // WORKING_VALUE: synthetic batch and pallet data in grams.
        const Feature Ready = Feature.Pallets | Feature.Refrigeration;

        [TestCase(8, 4, 6000, 2, 0, 9000)]
        [TestCase(7, 5, 3500, 2, 1, 8500)]
        [TestCase(3, 5, 3499, 1, 1, 4000)]
        [TestCase(1, 4, 6000, 0, 1, 1500)]
        public void PacksWholeCrates(int count, int slots, int limit, int full, int rest, int gross)
        {
            var r = Split(Ready, "A", count, 1000, slots, limit, 500);
            Assert.AreEqual(Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Success, r.Status);
            Assert.AreEqual(full, r.Result.Value.FullPallets);
            Assert.AreEqual(rest, r.Result.Value.RemainingCrates);
            Assert.AreEqual(gross, r.Result.Value.TotalGrossGrams);
        }

        [TestCase(1499)]
        [TestCase(500)]
        [TestCase(499)]
        public void CannotLoadOneCrate(int limit)
        {
            var r = Split(Ready, "A", 1, 1000, 4, limit, 500);
            Assert.AreEqual(Outcome.Infeasible, r.Status);
            Assert.IsNull(r.Result);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.Pallets, Verdict.Incompatible)]
        [TestCase(Feature.Refrigeration, Verdict.Incompatible)]
        public void ChecksEquipmentFirst(object declared, Verdict expected)
        {
            var r = Split((Feature?)declared, null, 0, 0, 0, 0, 0);
            Assert.AreEqual(expected, r.Fit);
            Assert.IsNull(r.Status);
            Assert.IsNull(r.Result);
        }

        [TestCase(null, 1L, 1L, 1L, 2L, 1L)]
        [TestCase(" ", 1L, 1L, 1L, 2L, 1L)]
        [TestCase(" A", 1L, 1L, 1L, 2L, 1L)]
        [TestCase("A", 0L, 1L, 1L, 2L, 1L)]
        [TestCase("A", 1L, 0L, 1L, 2L, 1L)]
        [TestCase("A", 1L, 1L, 0L, 2L, 1L)]
        [TestCase("A", 1L, 1L, 1L, 0L, 1L)]
        [TestCase("A", 1L, 1L, 1L, 2L, -1L)]
        [TestCase("A", long.MaxValue, 2L, 1L, 2L, 0L)]
        [TestCase("A", long.MaxValue, 1L, 1L, 3L, 2L)]
        [TestCase("A", long.MaxValue, 1L, long.MaxValue, long.MaxValue, 1L)]
        public void RejectsInvalidData(string id, long count, long mass, long slots, long limit, long tare)
        {
            var r = Split(Ready, id, count, mass, slots, limit, tare);
            Assert.AreEqual(Outcome.InvalidData, r.Status);
            Assert.IsNull(r.Result);
        }

        [Test]
        public void RepeatsAtMaximumRepresentableMass()
        {
            var first = Split(Ready, "A", long.MaxValue, 1, 1, 1, 0);
            Assert.AreEqual(long.MaxValue, first.Result.Value.TotalGrossGrams);
            Assert.AreEqual(long.MaxValue, first.Result.Value.FullPallets);
            Assert.AreEqual(first, Split(Ready, "A", long.MaxValue, 1, 1, 1, 0));
        }
    }
}
