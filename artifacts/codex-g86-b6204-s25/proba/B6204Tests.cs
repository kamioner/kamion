using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GelatoPrecool;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample temperatures and times.
    public sealed class B6204Tests
    {
        private const Feature Both = Feature.Pallets | Feature.Refrigeration;

        private static void Check(Outcome status, long? minute, params Measurement[] readings)
        {
            var result = Evaluate(Both, -200, -180, 5, readings);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(minute, result.ReadyMinute);
        }

        [Test]
        public void FirstEndInsideReadingAcrossMidnightIsRepeatable()
        {
            var data = new[] { new Measurement("z", 1438, 1440, -200),
                new Measurement("Z", 1440, 1448, -180), new Measurement("a", 1450, 1460, -190) };
            var original = (Measurement[])data.Clone();
            Check(Outcome.Ready, 1443, data);
            Check(Outcome.Ready, 1443, data);
            CollectionAssert.AreEqual(original, data);
        }

        [TestCase(9, null)]
        [TestCase(10, 10L)]
        public void GapOneMinuteBeforeTargetRestartsClock(int end, long? ready)
        {
            Check(ready.HasValue ? Outcome.Ready : Outcome.Infeasible, ready,
                new Measurement("a", 0, 4, -190), new Measurement("b", 5, end, -190));
        }

        [TestCase(-201)]
        [TestCase(-179)]
        public void ExcursionOneMinuteBeforeTargetRestartsClock(int temperature)
        {
            Check(Outcome.Ready, 10, new Measurement("a", 0, 4, -190),
                new Measurement("b", 4, 5, temperature), new Measurement("c", 5, 11, -190));
        }

        [Test]
        public void SingleAllowedTemperatureAndExactEnd()
        {
            var result = Evaluate(Both, -180, -180, 5, new[] { new Measurement("a", 0, 5, -180) });
            Assert.AreEqual(Outcome.Ready, result.Status);
            Assert.AreEqual(5L, result.ReadyMinute);
        }

        [Test]
        public void EmptyHistoryIsInfeasible() => Check(Outcome.Infeasible, null);

        [Test]
        public void NoWrapAtClockLimit()
        {
            Check(Outcome.Ready, long.MaxValue, new Measurement("a", long.MaxValue - 5, long.MaxValue, -190));
            Check(Outcome.Infeasible, null, new Measurement("a", long.MaxValue - 4, long.MaxValue, -190));
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase(Feature.Pallets, Verdict.Incompatible)]
        [TestCase(Feature.Refrigeration, Verdict.Incompatible)]
        [TestCase((Feature)8, Verdict.Unknown)]
        public void FitPrecedesValidation(Feature? declared, Verdict expected)
        {
            var result = Evaluate(declared, 1, 0, 0, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.Skipped, result.Status);
            Assert.IsNull(result.ReadyMinute);
        }

        [TestCase(null, 5, 6)]
        [TestCase(" ", 5, 6)]
        [TestCase("a", 5, 6)]
        [TestCase("b", 4, 6)]
        [TestCase("b", 0, 1)]
        [TestCase("b", 5, 5)]
        [TestCase("b", 7, 6)]
        public void InvalidTailVoidsEarlierSuccess(string id, int start, int end)
        {
            Check(Outcome.InvalidData, null, new Measurement("a", 0, 5, -190),
                new Measurement(id, start, end, -190));
        }

        [Test]
        public void InvalidInputs()
        {
            Check(Outcome.InvalidData, null, null);
            Check(Outcome.InvalidData, null, new Measurement("a", -1, 5, -190));
            var data = new[] { new Measurement("a", 0, 6, -190) };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Both, -180, -200, 5, data).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Both, -200, -180, 0, data).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Both, -200, -180, -1, data).Status);
        }
    }
}
