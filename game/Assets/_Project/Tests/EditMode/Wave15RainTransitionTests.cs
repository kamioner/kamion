using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic durations, step counts and initial conditions.
    public class Wave15RainTransitionTests
    {
        [TestCase(true, 3.0, 0.375f)]
        [TestCase(false, 5.0, 0.75f)]
        public void SplitStepsMatchSingleStep(bool raining, double elapsed, float expected)
        {
            float start = raining ? 0f : 1f;
            var single = new RainTransition(8, 20, start);
            var split = new RainTransition(8, 20, start);
            const int count = 10000;
            for (int i = 0; i < count; i++)
                split.Advance(raining, elapsed / count);

            Assert.That(single.Advance(raining, elapsed), Is.EqualTo(expected));
            Assert.That(split.Wetness, Is.EqualTo(single.Wetness).Within(1).Ulps);
        }

        [Test]
        public void ReversalAndPausePreserveCurrentLevel()
        {
            var rain = new RainTransition(8, 20);
            Assert.That(rain.Advance(true, 4), Is.EqualTo(0.5f));
            Assert.That(rain.Advance(false, 0), Is.EqualTo(0.5f));
            Assert.That(rain.Advance(false, 5), Is.EqualTo(0.25f));
            Assert.That(rain.Advance(true, 0), Is.EqualTo(0.25f));
            Assert.That(rain.Advance(true, 2), Is.EqualTo(0.5f));
        }

        [Test]
        public void OvershootDoesNotDelayReversalOrPublishGlobally()
        {
            float before = RoadWetness.Value;
            var rain = new RainTransition(8, 20);
            Assert.That(rain.Advance(true, double.MaxValue), Is.EqualTo(1f));
            Assert.That(RoadWetness.Value, Is.EqualTo(before));
            Assert.That(rain.Advance(false, 5), Is.EqualTo(0.75f));
            Assert.That(rain.Advance(false, double.MaxValue), Is.Zero);
            Assert.That(RoadWetness.Value, Is.EqualTo(before));
            Assert.That(rain.Advance(true, 2), Is.EqualTo(0.25f));
        }

        [TestCase(float.NaN, 0f)]
        [TestCase(-1f, 0f)]
        [TestCase(float.PositiveInfinity, 1f)]
        public void InitialValueMatchesRoadRange(float initial, float expected)
        {
            Assert.That(new RainTransition(8, 20, initial).Wetness, Is.EqualTo(expected));
        }

        [TestCase(0.0)]
        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void InvalidDurationsRejectedAndInvalidStepsIgnored(double seconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RainTransition(seconds, 20));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RainTransition(8, seconds));
            var rain = new RainTransition(8, 20, 0.5f);
            Assert.That(rain.Advance(true, seconds), Is.EqualTo(0.5f));
        }
    }
}
