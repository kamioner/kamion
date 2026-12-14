using System;
using NUnit.Framework;

namespace Game.Tests
{
    public class Wave18SprayTailTests
    {
        // EditMode has no direct Game.Audio reference. Bind once per independent trace.
        static Func<float, float, float, float> NewTrace()
        {
            var type = Type.GetType("TruckSim.Audio.SprayTail, Game.Audio", true);
            return (Func<float, float, float, float>)type.GetMethod("Advance")
                .CreateDelegate(typeof(Func<float, float, float, float>), Activator.CreateInstance(type));
        }

        // Synthetic inputs and sample intervals: WORKING_VALUE.
        [Test]
        public void RainEndsOnWetRoadThenRoadDriesAtConstantSpeed()
        {
            var advance = NewTrace();
            var rolling = (Func<float, int, float, float>)Type.GetType("TruckSim.Audio.LayerMath, Game.Audio", true)
                .GetMethod("TyreGain").CreateDelegate(typeof(Func<float, int, float, float>));

            const float speed = 0.75f;
            float Sample(bool rain, float wetness)
            {
                // Hold wet asphalt ID fixed to isolate continuous wetness. TyreGain normalizes by 25 m/s.
                float before = rolling(speed * 25f, 1, 1f);
                float spray = advance(speed, wetness, 0.25f);
                TestContext.WriteLine(FormattableString.Invariant(
                    $"rain={rain} speed={speed} wet={wetness} rolling={before:R} spray={spray:R}"));
                return spray;
            }

            float wet = Sample(true, 1f);
            Assert.That(wet, Is.Positive);
            Assert.That(Sample(false, 1f), Is.EqualTo(wet));
            float drying = Sample(false, 0.5f);
            Assert.That(drying, Is.GreaterThan(0f).And.LessThan(wet));
            Assert.That(Sample(false, 0f), Is.Zero);
        }

        [Test]
        public void SlowingThenStoppingOnWetRoadFadesToSilence()
        {
            var advance = NewTrace();
            float fast = advance(1f, 1f, 1f);
            float slow = advance(0.5f, 1f, 1f);
            Assert.That(slow, Is.GreaterThan(0f).And.LessThan(fast));
            float tail = advance(0f, 1f, 0.0625f);
            Assert.That(tail, Is.GreaterThan(0f).And.LessThan(slow));
            Assert.That(advance(0f, 1f, 1f), Is.Zero);
            TestContext.WriteLine($"fast={fast} slow={slow} stopping={tail} stopped=0");
        }

        [Test]
        public void SplitStepMatchesSingleStepAndPauseHoldsGain()
        {
            var split = NewTrace();
            float first = split(1f, 1f, 0.0625f);
            Assert.That(split(0f, 0f, 0f), Is.EqualTo(first));
            Assert.That(split(1f, 1f, 0.0625f), Is.EqualTo(NewTrace()(1f, 1f, 0.125f)));
        }

        [Test]
        public void InvalidInputsCannotPoisonLaterSamples()
        {
            var advance = NewTrace();
            Assert.That(advance(2f, 2f, 1f), Is.EqualTo(1f));
            Assert.That(advance(0f, 0f, float.NaN), Is.EqualTo(1f));
            Assert.That(advance(1f, float.NaN, 1f), Is.Zero);
            Assert.That(advance(-1f, 1f, 1f), Is.Zero);
            Assert.That(advance(1f, 1f, 1f), Is.EqualTo(1f));
        }
    }
}
