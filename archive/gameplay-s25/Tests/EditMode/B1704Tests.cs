using System;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using S = Game.Gameplay.ChillPreloadHold.Sample;
using static Game.Gameplay.ChillPreloadHold;

namespace Game.Tests.EditMode
{
    public class B1704Tests
    {
        [Test]
        public void EquipmentCheckPrecedesHistory()
        {
            AssertBlocked(null, V.Unknown);
            AssertBlocked(F.None, V.Incompatible);
        }

        static void AssertBlocked(F? declared, V expected)
        {
            var r = Check(declared, null, 20, 40, 10, 5, 10);
            Assert.AreEqual(expected, r.Status);
            Assert.IsFalse(r.CanLoad);
            Assert.IsNull(r.ContinuousSeconds);
            Assert.IsNull(r.RemainingSeconds);
        }

        [Test]
        public void TouchingIntervalsReachThresholdOnlyWithCurrentReading()
        {
            Verify(5, 10, new S(0,20), new S(5,40), new S(10,30));
            Verify(5, 0, new S(0,20), new S(5,40));
            Verify(10, 0, new S(0,20));
        }

        [Test]
        public void ExcursionOrGapRestartsHold()
        {
            Verify(6, 4, new S(0,20), new S(5,41), new S(6,40));
            Verify(5, 4, new S(6,20), new S(0,40), new S(11,41));
            Verify(11, 0, new S(0,20), new S(10,19));
            Verify(1, 0);
        }

        static void Verify(long ttl, long expected, params S[] samples)
        {
            var original = (S[])samples.Clone();
            var r = Check(F.Refrigeration, samples, 20, 40, 10, ttl, 10);
            Assert.AreEqual(V.Compatible, r.Status);
            Assert.AreEqual(expected, r.ContinuousSeconds);
            Assert.AreEqual(10 - expected, r.RemainingSeconds);
            Assert.AreEqual(expected >= 10, r.CanLoad);
            CollectionAssert.AreEqual(original, samples);
        }

        [Test]
        public void ZeroHoldRequiresReadingAndDoesNotOverflow()
        {
            Assert.IsFalse(Check(F.Refrigeration, Array.Empty<S>(), 0, 0, 0, 1, 0).CanLoad);
            var samples = new[] { new S(0,-2), new S(long.MaxValue,-2) };
            var r = Check(F.Refrigeration, samples, -2, -2, long.MaxValue, long.MaxValue, 0);
            Assert.IsTrue(r.CanLoad);
            Assert.AreEqual(long.MaxValue, r.ContinuousSeconds);
            Assert.AreEqual(0L, r.RemainingSeconds);
        }

        [Test]
        public void RejectsInvalidInputs()
        {
            var empty = Array.Empty<S>();
            Assert.Throws<ArgumentNullException>(() => Check(F.Refrigeration, null, 20, 40, 10, 5, 10));
            Assert.Throws<ArgumentException>(() => Check(F.Refrigeration,
                new[] { new S(0,20), new S(0,40) }, 20, 40, 10, 5, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(F.Refrigeration,
                new[] { new S(-1,20) }, 20, 40, 10, 5, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(F.Refrigeration, empty, 41, 40, 10, 5, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(F.Refrigeration, empty, 20, 40, -1, 5, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(F.Refrigeration, empty, 20, 40, 10, 0, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(F.Refrigeration, empty, 20, 40, 10, 5, -1));
        }
    }
}
