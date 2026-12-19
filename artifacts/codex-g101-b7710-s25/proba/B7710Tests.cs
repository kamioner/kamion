using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.CulletResidue;

namespace Game.Tests.EditMode
{
    public class B7710Tests
    {
        // WORKING_VALUE: synthetic masses in grams and limits in ppm.
        const Feature Bulk = Feature.LooseBulk;

        [TestCase(17L, 9990L, 1000, 7L)]
        [TestCase(17L, 9989L, 1000, 8L)]
        [TestCase(10L, 9990L, 1000, 0L)]
        [TestCase(9L, 9990L, 1000, 0L)]
        [TestCase(17L, 9990L, 0, 17L)]
        [TestCase(0L, 1L, 0, 0L)]
        [TestCase(long.MaxValue, 1L, 1000000, 0L)]
        [TestCase(long.MaxValue, 1L, 999999, long.MaxValue - 999999)]
        [TestCase(long.MaxValue, long.MaxValue - 1, 500000, 1L)]
        [TestCase(long.MaxValue, long.MaxValue, 999999, 0L)]
        public void Minimum(long residue, long load, int ppm, long expected)
        {
            var result = Calculate(Bulk, residue, load, ppm);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(expected, result.RemoveGrams);
            decimal left = residue - result.RemoveGrams.Value;
            Assert.LessOrEqual(left * 1000000, (load + left) * ppm);
            if (expected > 0)
                Assert.Greater((left + 1) * 1000000, (load + left + 1) * ppm);
        }

        [TestCase(-1L, 1L, 0, Outcome.InvalidInput)]
        [TestCase(1L, -1L, 0, Outcome.InvalidInput)]
        [TestCase(1L, 1L, -1, Outcome.InvalidInput)]
        [TestCase(1L, 1L, 1000001, Outcome.InvalidInput)]
        [TestCase(1L, 0L, 0, Outcome.Infeasible)]
        [TestCase(0L, 0L, 1000000, Outcome.Infeasible)]
        public void NoSolution(long residue, long load, int ppm, Outcome expected)
        {
            var result = Calculate(Bulk, residue, load, ppm);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.RemoveGrams);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)12, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.Pallets, Verdict.Incompatible)]
        public void FitFirst(Feature? declared, Verdict expected)
        {
            var result = Calculate(declared, -1, 1, 0);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.FitRejected, result.Status);
            Assert.IsNull(result.RemoveGrams);
        }

        [Test]
        public void Repeatable()
        {
            const Feature declared = Bulk | Feature.Pallets;
            var first = Calculate(declared, 17, 9990, 1000);
            Assert.AreEqual(7L, first.RemoveGrams);
            Calculate(Bulk, 17, 9990, 0);
            Assert.AreEqual(first, Calculate(declared, 17, 9990, 1000));
        }
    }
}
