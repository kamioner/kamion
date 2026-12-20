using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CulletHopper;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All examples are WORKING_VALUE.
    public class B7707Tests
    {
        [TestCase(80, 51, 10, 10, 15, 14, 40)] // Last minute, rounded up.
        [TestCase(80, 50, 10, 10, 14, 13, 50)]
        [TestCase(80, 20, 0, 0, 11, 10, 80)]
        [TestCase(80, 100, 30, 18, 19, 18, 0)]
        [TestCase(80, 40, 10, 14, 20, 14, 40)]
        public void Earliest(long initial, long load, long rate, long open, long close,
            long minute, long before)
        {
            var result = Schedule(Feature.LooseBulk | Feature.Pallets, "H", "D",
                100, initial, load, rate, 10, open, close);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Scheduled, result.State);
            Assert.AreEqual(minute, result.Result?.Minute);
            Assert.AreEqual(before, result.Result?.BeforeG);
            Assert.AreEqual(before + load, result.Result?.AfterG);
        }

        [TestCase(21, 0, 20)]
        [TestCase(101, 100, 20)]
        [TestCase(51, 10, 14)]
        [TestCase(1, 1, 10)]
        public void CannotDrop(long load, long rate, long close)
        {
            var result = Schedule(Feature.LooseBulk, "H", "D", 100, 80, load, rate, 10, 0, close);
            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.IsNull(result.Result);
        }

        [TestCase(null, "D", 100, 80, 1, 1, 0, 0, 1)]
        [TestCase("H", " ", 100, 80, 1, 1, 0, 0, 1)]
        [TestCase("H", "D", 0, 0, 1, 1, 0, 0, 1)]
        [TestCase("H", "D", 100, -1, 1, 1, 0, 0, 1)]
        [TestCase("H", "D", 100, 101, 1, 1, 0, 0, 1)]
        [TestCase("H", "D", 100, 80, 0, 1, 0, 0, 1)]
        [TestCase("H", "D", 100, 80, 1, -1, 0, 0, 1)]
        [TestCase("H", "D", 100, 80, 1, 1, -1, 0, 1)]
        [TestCase("H", "D", 100, 80, 1, 1, 0, -1, 1)]
        [TestCase("H", "D", 100, 80, 1, 1, 0, 1, 1)]
        [TestCase("H", "D", 100, 80, 1, 1, 0, 2, 1)]
        public void Invalid(string hopper, string id, long capacity, long initial,
            long load, long rate, long arrival, long open, long close)
        {
            var result = Schedule(Feature.LooseBulk, hopper, id, capacity, initial,
                load, rate, arrival, open, close);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.IsNull(result.Result);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.Pallets, Verdict.Incompatible)]
        public void FitFirst(Feature? declared, Verdict expected)
        {
            var result = Schedule(declared, null, null, 0, 0, 0, 0, 0, 0, 0);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Status.BlockedByFit, result.State);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void LargeValuesAreRepeatable()
        {
            const long max = long.MaxValue;
            var first = Schedule(Feature.LooseBulk, "H", "D", max, max, max, max, 1, max - 1, max);
            Assert.AreEqual(max - 1, first.Result?.Minute);
            Assert.AreEqual(0L, first.Result?.BeforeG);
            Assert.AreEqual(max, first.Result?.AfterG);
            Assert.AreEqual(first, Schedule(Feature.LooseBulk, "H", "D", max, max, max, max, 1, max - 1, max));
            Assert.AreEqual(Status.Infeasible,
                Schedule(Feature.LooseBulk, "H", "D", max, max, max, 1, 1, 1, max).State);
        }
    }
}
