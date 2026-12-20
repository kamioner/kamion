using System;
using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All example minutes and stage IDs are WORKING_VALUE.
    public sealed class B6608Tests
    {
        [TestCase(20, 10, 90, 140, 120, 15, "z")]
        [TestCase(10, 20, 110, 125, 120, 0, "A")]
        [TestCase(20, 20, 90, 130, 120, 5, "A,z")]
        [TestCase(20, 20, 120, 125, 120, 0, "A,a,z")]
        [TestCase(20, 10, 130, 129, 130, -6, "a")]
        public void ParallelSetup(int dome, int optics, int power, int show, int start, int slack, string ids)
        {
            var run = DomeSetup.Calculate(Feature.Pallets | Feature.Refrigeration,
                100, dome, optics, power, 5, show, "z", "A", "a");
            Assert.AreEqual(Verdict.Compatible, run.Status);
            Assert.AreEqual(start, run.Result.CalibrationStartMinute);
            Assert.AreEqual(start + 5, run.Result.ReadyMinute);
            Assert.AreEqual(slack, run.Result.SlackMinutes);
            Assert.AreEqual(slack >= 0, run.Result.OnTime);
            CollectionAssert.AreEqual(ids.Split(','), run.Result.LimitingStageIds);
        }

        [Test]
        public void RepeatAcrossMidnight()
        {
            for (int i = 0; i < 2; i++)
            {
                var result = DomeSetup.Calculate(Feature.Pallets, 1439, 0, 2, 1441, 0, 1441,
                    "z", "A", "a").Result;
                Assert.AreEqual(1441, result.ReadyMinute);
                CollectionAssert.AreEqual(new[] { "A", "a" }, result.LimitingStageIds);
            }
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void NoSchedule(Feature? declared, Verdict expected)
        {
            var run = DomeSetup.Calculate(declared, long.MaxValue, 1, 1, 0, 1, 0, "z", "A", "a");
            Assert.AreEqual(expected, run.Status);
            Assert.IsNull(run.Result);
        }

        [TestCase(null)]
        [TestCase(" ")]
        [TestCase(" z")]
        [TestCase("A")]
        [TestCase("a")]
        public void InvalidId(string id)
        {
            Assert.Throws<ArgumentException>(() =>
                DomeSetup.Calculate(Feature.Pallets, 0, 1, 1, 0, 1, 3, id, "A", "a"));
        }

        [TestCase(-1, 0, 0, 0, 0, 0)]
        [TestCase(0, -1, 0, 0, 0, 0)]
        [TestCase(0, 0, -1, 0, 0, 0)]
        [TestCase(0, 0, 0, -1, 0, 0)]
        [TestCase(0, 0, 0, 0, -1, 0)]
        [TestCase(0, 0, 0, 0, 0, -1)]
        public void Negative(int unload, int dome, int optics, int power, int calibration, int show)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                DomeSetup.Calculate(Feature.Pallets, unload, dome, optics, power, calibration, show, "z", "A", "a"));
        }

        [TestCase(1, 0, 0)]
        [TestCase(0, 1, 0)]
        [TestCase(0, 0, 1)]
        public void Overflow(int dome, int optics, int calibration)
        {
            Assert.Throws<OverflowException>(() =>
                DomeSetup.Calculate(Feature.Pallets, long.MaxValue, dome, optics, 0, calibration, 0, "z", "A", "a"));
        }
    }
}
