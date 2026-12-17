using System;
using Model = Game.Gameplay.ChillPowerInterruptions;
using P = Game.Gameplay.ChillPowerInterruptions.Period;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1711Tests
    {
        private const F R = F.Refrigeration;
        private static readonly P Trip = new P(10, 40);
        private static readonly P[] Empty = Array.Empty<P>();

        private static void Check(P trip, P[] gen, P[] shore, long limit, long? first, params P[] gaps)
        {
            var result = Model.Evaluate(R, trip, gen, shore, limit);
            Assert.AreEqual(V.Compatible, result.Status);
            Assert.AreEqual(first, result.FirstThresholdAt);
            Assert.AreEqual(gaps.Length, result.Gaps.Count);
            for (int i = 0; i < gaps.Length; i++)
                Assert.AreEqual(gaps[i], result.Gaps[i]);
        }

        [Test]
        public void DeclarationGatesCalculation()
        {
            foreach (F? f in new F?[] { null, F.None, (F)8 })
            {
                var result = Model.Evaluate(f, default, null, null, 0);
                Assert.AreEqual(f == F.None ? V.Incompatible : V.Unknown, result.Status);
                Assert.AreEqual(0, result.Gaps.Count);
                Assert.AreEqual(null, result.FirstThresholdAt);
            }
        }

        [Test]
        public void SeamlessSwitch()
        {
            Check(Trip, new[] { new P(10, 25) }, new[] { new P(25, 40) }, 5, null);
        }

        [Test]
        public void ShortGapsDoNotAccumulate()
        {
            var gen = new[] { new P(28, 40), new P(10, 15) };
            Check(Trip, gen, new[] { new P(19, 24) }, 5, null, new P(15, 19), new P(24, 28));
            Assert.AreEqual(new P(28, 40), gen[0]);
            Assert.AreEqual(new P(10, 15), gen[1]);
        }

        [Test]
        public void NoPower()
        {
            Check(Trip, Empty, Empty, 5, 15, Trip);
        }

        [Test]
        public void ClipOverlapsAndKeepFirstExactThreshold()
        {
            Check(Trip, new[] { new P(0, 14), new P(20, 23), new P(32, 50) },
                new[] { new P(12, 15), new P(12, 15), new P(21, 22), new P(40, 60) },
                5, 20, new P(15, 20), new P(23, 32));
        }

        [Test]
        public void FirstShortGapThenLongTail()
        {
            Check(Trip, Empty, new[] { new P(11, 30) }, 5, 35, new P(10, 11), new P(30, 40));
        }

        [Test]
        public void ExtremeTimes()
        {
            var trip = new P(long.MaxValue - 5, long.MaxValue);
            Check(trip, Empty, Empty, 5, long.MaxValue, trip);
            Check(trip, Empty, Empty, long.MaxValue, null, trip);
        }

        [Test]
        public void RejectInvalidInput()
        {
            Assert.Throws<ArgumentNullException>(() => Model.Evaluate(R, Trip, null, Empty, 5));
            Assert.Throws<ArgumentNullException>(() => Model.Evaluate(R, Trip, Empty, null, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => Model.Evaluate(R, Trip, Empty, Empty, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Model.Evaluate(R, default, Empty, Empty, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => Model.Evaluate(R, Trip, new[] { new P(-1, 1) }, Empty, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => Model.Evaluate(R, Trip, Empty, new[] { new P(9, 8) }, 5));
        }
    }
}
