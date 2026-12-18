using System;
using Game.Gameplay;
using NUnit.Framework;
using D = Game.Gameplay.PressBuffer.Delivery;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic minutes, sheet counts and IDs.
    public class B6408Tests
    {
        [Test]
        public void SimultaneousDeliveriesResumeWithRemainderAcrossMidnight()
        {
            var events = new[] { new D("z", 1440, 2), new D("Z", 1440, 1), new D("a", 1442, 6) };
            var original = (D[])events.Clone();
            var run = PressBuffer.Simulate(F.Pallets, 1438, 1444, 7, 5, events);
            Assert.AreEqual(V.Compatible, run.Status);
            var result = run.Outcome.Value;
            Assert.AreEqual(1439L, result.FirstStopMinute);
            Assert.AreEqual(3L, result.StoppedMinutes);
            Assert.AreEqual(1L, result.FinalSheets);
            Assert.AreEqual(run, PressBuffer.Simulate(F.Pallets, 1438, 1444, 7, 5, events));
            CollectionAssert.AreEqual(original, events);
        }

        [Test]
        public void AddsBeforeConsumptionAndExcludesEnd()
        {
            var events = new[] { new D("a", 9, 9), new D("b", 10, 2), new D("c", 10, 3),
                new D("d", 11, 5), new D("e", 12, 9) };
            var result = PressBuffer.Simulate(F.Pallets | F.Refrigeration, 10, 12, 0, 5, events).Outcome.Value;
            Assert.IsNull(result.FirstStopMinute);
            Assert.AreEqual(0L, result.StoppedMinutes);
            Assert.AreEqual(0L, result.FinalSheets);
        }

        [TestCase(0, 0, 2)]
        [TestCase(4, 4, 2)]
        [TestCase(5, 5, 0)]
        public void EmptyWindowOrShortage(int stock, int remaining, int duration)
        {
            var result = PressBuffer.Simulate(F.Pallets, 0, duration, stock, 5, Array.Empty<D>()).Outcome.Value;
            Assert.AreEqual(duration == 0 ? (long?)null : 0L, result.FirstStopMinute);
            Assert.AreEqual(duration, result.StoppedMinutes);
            Assert.AreEqual(remaining, result.FinalSheets);
        }

        [TestCase(null, V.Unknown)]
        [TestCase((F)8, V.Unknown)]
        [TestCase(F.None, V.Incompatible)]
        [TestCase(F.LooseBulk, V.Incompatible)]
        public void RefusedCourseHasNoOutcome(F? declared, V expected)
        {
            var run = PressBuffer.Simulate(declared, 0, 1, 5, 5, Array.Empty<D>());
            Assert.AreEqual(expected, run.Status);
            Assert.IsNull(run.Outcome);
        }

        [Test]
        public void RejectsInvalidParameters()
        {
            var empty = Array.Empty<D>();
            Assert.Throws<ArgumentNullException>(() => PressBuffer.Simulate(F.Pallets, 0, 1, 0, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => PressBuffer.Simulate(F.Pallets, -1, 1, 0, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => PressBuffer.Simulate(F.Pallets, 2, 1, 0, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => PressBuffer.Simulate(F.Pallets, 0, 1, -1, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => PressBuffer.Simulate(F.Pallets, 0, 1, 0, 0, empty));
        }

        [Test]
        public void RejectsInvalidEvents()
        {
            void Run(params D[] events) => PressBuffer.Simulate(F.Pallets, 0, 3, 0, 1, events);
            Assert.Throws<ArgumentException>(() => Run(default(D)));
            Assert.Throws<ArgumentException>(() => Run(new D(" ", 0, 1)));
            Assert.Throws<ArgumentException>(() => Run(new D("a", 0, 1), new D("a", 1, 1)));
            Assert.Throws<ArgumentException>(() => Run(new D("a", 1, 1), new D("b", 0, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new D("a", -1, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new D("a", 0, 0)));
        }

        [Test]
        public void ChecksPeakStockAndHandlesLongWindow()
        {
            const long max = long.MaxValue;
            Assert.Throws<OverflowException>(() => PressBuffer.Simulate(F.Pallets, 0, 1, max, 1,
                new[] { new D("a", 0, 1) }));
            var result = PressBuffer.Simulate(F.Pallets, 0, max, max, max,
                new[] { new D("a", max - 1, max) }).Outcome.Value;
            Assert.AreEqual(1L, result.FirstStopMinute);
            Assert.AreEqual(max - 2, result.StoppedMinutes);
            Assert.AreEqual(0L, result.FinalSheets);
        }
    }
}
