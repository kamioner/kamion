using Game.Core;
using Game.Vehicle.Runtime;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class Wave29B838Tests
    {
        // WORKING_VALUE: simulation inputs, including a pause and time beyond a full extra cycle.
        [TestCase(0.25f)]
        [TestCase(0.5f)]
        [TestCase(0.75f)]
        [TestCase(1f)]
        public void SwitchOffDuringDrying(float cycleFraction)
        {
            var drive = new WiperDrive();
            var rain = new RainTransition(2, 3, 1f);
            drive.CycleMode();
            drive.CycleMode();
            Advance(drive, rain, WiperDrive.SlowSeconds * .25f);
            drive.CycleMode();
            drive.CycleMode();
            // Switch off before the park boundary, where Slow would start another cycle.
            Advance(drive, rain, WiperDrive.SlowSeconds * (cycleFraction - .25f));
            Assert.That(drive.Parks, Is.EqualTo(cycleFraction == 1f ? 1 : 0));
            Assert.That(drive.Mode, Is.EqualTo(WiperMode.Off));
            Assert.That(rain.Wetness, Is.InRange(0.01f, 0.99f));

            var resumed = drive.CaptureSnapshot().Restore();
            var drying = rain.CaptureSnapshot().Restore();

            Assert.That(resumed, Is.Not.SameAs(drive));
            Assert.That(drying, Is.Not.SameAs(rain));
            TestContext.WriteLine("step,dt,run,phase,stroke,direction,wetness,starts,parks");
            int step = 0;
            foreach (float dt in new[] { 0f, .1f, .2f, .3f, .3f, .1f, 1.2f, 1f })
            {
                Advance(drive, rain, dt);
                Advance(resumed, drying, dt);
                Trace(step, dt, "continuous", drive, rain);
                Trace(step, dt, "resume", resumed, drying);
                AssertSame(drive, resumed, rain, drying);
                step++;
            }
            Assert.That(resumed.Starts, Is.EqualTo(1));
            Assert.That(resumed.Parks, Is.EqualTo(1));
            Assert.That(resumed.Phase, Is.Zero);
            Assert.That(drying.Wetness, Is.Zero);
        }

        [Test]
        public void ParkedIntermittentKeepsRemainingWait()
        {
            var drive = new WiperDrive();
            drive.CycleMode();
            var rain = new RainTransition(2, 3, 1f);
            float halfWait = WiperDrive.IntermittentPause / 2;
            Advance(drive, rain, WiperDrive.SlowSeconds + halfWait);
            var savedDrive = drive.CaptureSnapshot();
            var savedRain = rain.CaptureSnapshot();
            var resumed = savedDrive.Restore();
            var drying = savedRain.Restore();
            foreach (float dt in new[] { halfWait / 2, halfWait / 2, WiperDrive.SlowSeconds })
            {
                Advance(drive, rain, dt);
                Advance(resumed, drying, dt);
                AssertSame(drive, resumed, rain, drying);
            }
            Assert.That(resumed.Starts, Is.EqualTo(2));
            Assert.That(resumed.Parks, Is.EqualTo(2));
            Assert.That(savedDrive.Restore().Parks, Is.EqualTo(1));
            Assert.That(savedRain.Restore().Wetness, Is.GreaterThan(drying.Wetness));
        }

        static void AssertSame(WiperDrive drive, WiperDrive resumed, RainTransition rain, RainTransition drying)
        {
            Assert.That(resumed.Mode, Is.EqualTo(drive.Mode));
            Assert.That(resumed.Phase, Is.EqualTo(drive.Phase));
            Assert.That(WiperDrive.StrokeFraction(resumed.Phase), Is.EqualTo(WiperDrive.StrokeFraction(drive.Phase)));
            Assert.That(resumed.Starts, Is.EqualTo(drive.Starts));
            Assert.That(resumed.Parks, Is.EqualTo(drive.Parks));
            Assert.That(resumed.SecondsSincePark, Is.EqualTo(drive.SecondsSincePark));
            Assert.That(resumed.PreviousCycleSeconds, Is.EqualTo(drive.PreviousCycleSeconds));
            Assert.That(resumed.CycleSeconds, Is.EqualTo(drive.CycleSeconds));
            Assert.That(drying.Wetness, Is.EqualTo(rain.Wetness));
        }

        static void Advance(WiperDrive drive, RainTransition rain, float dt)
        {
            drive.Step(dt);
            rain.Advance(false, dt);
        }

        static void Trace(int step, float dt, string run, WiperDrive drive, RainTransition rain)
        {
            float phase = drive.Phase;
            string direction = phase == 0 ? "park" : phase == .5f ? "turn" : phase < .5f ? "out" : "back";
            TestContext.WriteLine(System.FormattableString.Invariant(
                $"{step},{dt:R},{run},{phase:R},{WiperDrive.StrokeFraction(phase):R},{direction},{rain.Wetness:R},{drive.Starts},{drive.Parks}"));
        }
    }
}
