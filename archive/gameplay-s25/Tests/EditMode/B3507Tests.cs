using Game.Gameplay;
using Decision = Game.Gameplay.QuarrySampleSpread.Decision;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE scenario inputs.
    public class B3507Tests
    {
        [Test]
        public void OddAtLimits()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 12, 8, 10 }, 4, 10,
                CargoFit.Verdict.Compatible, Decision.Accepted, 4, 10m);
        }

        [Test]
        public void EvenHalfAbove()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 11, 9, 12, 10 }, 3, 10,
                CargoFit.Verdict.Compatible, Decision.AboveContractLimit, 3, 10.5m);
        }

        [Test]
        public void EvenAtLimit()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 12, 9, 11, 8 }, 4, 10,
                CargoFit.Verdict.Compatible, Decision.Accepted, 4, 10m);
        }

        [Test]
        public void RepeatBeforeRejection()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 25, 20, 22 }, 4, 10,
                CargoFit.Verdict.Compatible, Decision.RepeatSampling, 5, 22m);
        }

        [Test]
        public void RepeatBelowLimit()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 0, 1000, 1 }, 999, 2,
                CargoFit.Verdict.Compatible, Decision.RepeatSampling, 1000, 1m);
        }

        [Test]
        public void AllMaximum()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 1000, 1000, 1000 }, 0, 1000,
                CargoFit.Verdict.Compatible, Decision.Accepted, 0, 1000m);
        }

        [Test]
        public void AllZero()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 0, 0, 0 }, 0, 0,
                CargoFit.Verdict.Compatible, Decision.Accepted, 0, 0m);
        }

        [Test]
        public void Missing()
        {
            Check(CargoFit.Feature.LooseBulk, null, 1, 1,
                CargoFit.Verdict.Compatible, Decision.InvalidInput, null, null);
        }

        [Test]
        public void TooFew()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 1, 2 }, 1, 1,
                CargoFit.Verdict.Compatible, Decision.InvalidInput, null, null);
        }

        [Test]
        public void Negative()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 1, 2, -1 }, 1, 1,
                CargoFit.Verdict.Compatible, Decision.InvalidInput, null, null);
        }

        [Test]
        public void OverflowGuard()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 0, 2147483647, 2147483647 }, 1, 1,
                CargoFit.Verdict.Compatible, Decision.InvalidInput, null, null);
        }

        [Test]
        public void InvalidLimit0()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 1, 1, 1 }, -1, 1,
                CargoFit.Verdict.Compatible, Decision.InvalidInput, null, null);
        }

        [Test]
        public void InvalidLimit1()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 1, 1, 1 }, 1001, 1,
                CargoFit.Verdict.Compatible, Decision.InvalidInput, null, null);
        }

        [Test]
        public void InvalidLimit2()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 1, 1, 1 }, 1, -1,
                CargoFit.Verdict.Compatible, Decision.InvalidInput, null, null);
        }

        [Test]
        public void InvalidLimit3()
        {
            Check(CargoFit.Feature.LooseBulk, new[] { 1, 1, 1 }, 1, 1001,
                CargoFit.Verdict.Compatible, Decision.InvalidInput, null, null);
        }

        [Test]
        public void Gate0()
        {
            Check(null, null, -1, -1,
                CargoFit.Verdict.Unknown, Decision.NotEvaluated, null, null);
        }

        [Test]
        public void Gate1()
        {
            Check((CargoFit.Feature)8, null, -1, -1,
                CargoFit.Verdict.Unknown, Decision.NotEvaluated, null, null);
        }

        [Test]
        public void Gate2()
        {
            Check(CargoFit.Feature.None, null, -1, -1,
                CargoFit.Verdict.Incompatible, Decision.NotEvaluated, null, null);
        }

        private static void Check(CargoFit.Feature? declared, int[] samples, int spreadLimit, int contractLimit,
            CargoFit.Verdict fit, Decision outcome, int? spread, decimal? median)
        {
            var original = (int[])samples?.Clone();
            var result = QuarrySampleSpread.Evaluate(declared, samples, spreadLimit, contractLimit);
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(outcome, result.Outcome);
            Assert.AreEqual(spread, result.SpreadPermille);
            Assert.AreEqual(median, result.MedianPermille);
            Assert.AreEqual(original, samples);
        }
    }
}
