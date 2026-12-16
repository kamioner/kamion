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
            Advance(drive, rain, WiperDrive.SlowSeconds * cycleFraction);
            drive.CycleMode();
            drive.CycleMode();
            Assert.That(drive.Mode, Is.EqualTo(WiperMode.Off));
            Assert.That(rain.Wetness, Is.InRange(0.01f, 0.99f));

            var resumed = new WiperDrive();
            var drying = new RainTransition(2, 3, rain.Wetness);

            TestContext.WriteLine("step,dt,run,phase,stroke,direction,wetness,starts,parks");
            int step = 0;
            foreach (float dt in new[] { 0f, .1f, .2f, .3f, .3f, .1f, 1.2f, 1f })
            {
                Advance(drive, rain, dt);
                Advance(resumed, drying, dt);
                Trace(step, dt, "continuous", drive, rain);
                Trace(step, dt, "resume", resumed, drying);
                step++;
            }
            Assert.That(resumed.Starts, Is.EqualTo(1));
            Assert.That(resumed.Parks, Is.EqualTo(1));
            Assert.That(resumed.Phase, Is.Zero);
            Assert.That(drying.Wetness, Is.Zero);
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
