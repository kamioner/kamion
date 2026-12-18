using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BilliardFrameNest;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic batches and crate dimensions in mm.
    public class B6006Tests
    {
        [TestCase(129, 5, Outcome.NoRoom, 0, 99)]
        [TestCase(130, 5, Outcome.Partial, 1, 0)]
        [TestCase(149, 5, Outcome.Partial, 1, 19)]
        [TestCase(170, 5, Outcome.Partial, 3, 0)]
        [TestCase(177, 5, Outcome.Partial, 3, 7)]
        [TestCase(177, 2, Outcome.Complete, 2, 27)]
        [TestCase(130, 1, Outcome.Complete, 1, 0)]
        public void FitsPrefix(int height, int count, Outcome status, int loaded, int clearance)
        {
            var batch = new Batch("A", count, 100, 20);
            var crate = new Crate(height, 10, 20);
            var result = Pack(batch, crate, Feature.Pallets | Feature.Refrigeration);
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(loaded, result.Loaded);
            Assert.AreEqual(clearance, result.ClearanceMm);
            Assert.AreEqual(result, Pack(batch, crate, Feature.Pallets));
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void StopsBeforeValidation(object declaration, Verdict expected)
        {
            var result = Pack(default, default, (Feature?)declaration);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.AreEqual(0, result.Loaded);
            Assert.IsNull(result.ClearanceMm);
        }

        [TestCase(null, 1, 1, 1, 10, 0, 0)]
        [TestCase(" ", 1, 1, 1, 10, 0, 0)]
        [TestCase(" A", 1, 1, 1, 10, 0, 0)]
        [TestCase("A", 0, 1, 1, 10, 0, 0)]
        [TestCase("A", 1, -1, 1, 10, 0, 0)]
        [TestCase("A", 1, 1, 0, 10, 0, 0)]
        [TestCase("A", 1, 1, 1, 0, 0, 0)]
        [TestCase("A", 1, 1, 1, 10, -1, 0)]
        [TestCase("A", 1, 1, 1, 10, 0, -1)]
        [TestCase("A", 1, 1, 1, int.MaxValue, int.MaxValue, 1)]
        public void RejectsInvalidData(string id, int count, int first, int step, int height, int bottom, int lid)
        {
            var result = Pack(new Batch(id, count, first, step), new Crate(height, bottom, lid), Feature.Pallets);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.Loaded);
            Assert.IsNull(result.ClearanceMm);
        }

        [TestCase(1, int.MaxValue, 0)]
        [TestCase(int.MaxValue, 1, int.MaxValue - 1)]
        public void BoundsArithmetic(int step, int loaded, int clearance)
        {
            var result = Pack(new Batch("A", int.MaxValue, 1, step),
                new Crate(int.MaxValue, 0, 0), Feature.Pallets);
            Assert.AreEqual(loaded, result.Loaded);
            Assert.AreEqual(clearance, result.ClearanceMm);
        }
    }
}
