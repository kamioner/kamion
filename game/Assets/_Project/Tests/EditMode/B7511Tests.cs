using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ClockDialSwap;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses in grams.
    public class B7511Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;

        [Test]
        public void HeavierReturnsKeepFirstBreachAndLaterPeak()
        {
            var load = new[] { ("A", "1", 10L), ("a", "2", 30L), ("B", "3", 20L) };
            var route = new[] { ("a", 40L), ("A", 30L), ("B", 5L) };
            var first = Evaluate(P, 60, load, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            var r = first.Swap.Value;
            Assert.AreEqual(60L, r.StartG);
            Assert.AreEqual(90L, r.PeakG);
            Assert.AreEqual(75L, r.FinalG);
            Assert.AreEqual(1, r.FirstOverLimitStop);
            Assert.AreEqual(first, Evaluate(P, 60, load, route));
            Assert.AreEqual(("A", "1", 10L), load[0]);
            Assert.AreEqual(("a", 40L), route[0]);
        }

        [Test]
        public void StartCountsAndEqualityFits()
        {
            var load = new[] { ("Z", "d", 50L) };
            var route = new[] { ("Z", 5L) };
            var r = Evaluate(P, 49, load, route).Swap.Value;
            Assert.AreEqual(0, r.FirstOverLimitStop);
            Assert.AreEqual(50L, r.PeakG);
            Assert.IsNull(Evaluate(P, 50, load, route).Swap.Value.FirstOverLimitStop);
            Assert.AreEqual(50L, Evaluate(P, 50, load, Array.Empty<(string, long)>()).Swap.Value.FinalG);
        }

        [Test]
        public void IssueBeforeReturnAvoidsFalseOverflow()
        {
            var r = Evaluate(P, long.MaxValue, new[] { ("Z", "d", long.MaxValue) },
                new[] { ("Z", long.MaxValue) }).Swap.Value;
            Assert.AreEqual(long.MaxValue, r.FinalG);
            Assert.IsNull(r.FirstOverLimitStop);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Evaluate(null, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Swap);
            var missing = Evaluate(CargoFit.Feature.None, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.IsNull(missing.Swap);
        }

        [Test]
        public void InvalidManifestAndRoute()
        {
            var load = new[] { ("A", "d", 1L) };
            var route = new[] { ("A", 2L) };
            Assert.Throws<ArgumentNullException>(() => Evaluate(P, 1, null, route));
            Assert.Throws<ArgumentNullException>(() => Evaluate(P, 1, load, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(P, -1, load, route));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(P, 1, load, new[] { ("A", 0L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(P, 1, new[] { ("A", "d", -1L) }, route));
            Assert.Throws<ArgumentException>(() => Evaluate(P, 1, new[] { ("A", " ", 1L) }, route));
            Assert.Throws<ArgumentException>(() => Evaluate(P, 1, new[] { ("A", "d", 1L), ("B", "d", 1L) }, route));
            Assert.Throws<ArgumentException>(() => Evaluate(P, 1, new[] { ("A", "d", 1L), ("A", "e", 1L) }, route));
            Assert.Throws<ArgumentException>(() => Evaluate(P, 1, load, new[] { ("B", 1L) }));
            Assert.Throws<ArgumentException>(() => Evaluate(P, 1, load, new[] { ("A", 2L), ("A", 1L) }));
        }

        [Test]
        public void OverflowAtStartAndReturn()
        {
            var route = new[] { ("A", long.MaxValue) };
            Assert.Throws<OverflowException>(() => Evaluate(P, 1,
                new[] { ("A", "x", long.MaxValue), ("B", "y", 1L) }, route));
            Assert.Throws<OverflowException>(() => Evaluate(P, 1,
                new[] { ("A", "x", 1L), ("B", "y", 1L) }, route));
        }
    }
}
