using NUnit.Framework;
using TruckSim.Audio;

namespace Game.Tests
{
    public sealed class Wave13retarderTests
    {
        // Synthetic inputs (WORKING_VALUE), using the operating point in DrivelineSfxTests.
        static (float tone, float flow) Gains(float fill, float powerW) =>
            (LayerMath.RetarderToneGain(fill, 1600f, 0.5f),
             LayerMath.RetarderFlowGain(powerW, 600e3f, 0.5f));

        [Test]
        public void Retarder_ReleaseReturnsToSilenceAndReengagementRepeatsRamp()
        {
            // At constant shaft speed the no-retarder reference is identical at every step.
            var off = Gains(0f, 0f);
            Assert.AreEqual(0f, off.tone);
            Assert.AreEqual(0f, off.flow);

            var rising = Gains(0.5f, 150e3f);
            var full = Gains(1f, 600e3f);
            var falling = Gains(0.25f, 75e3f);
            var released = Gains(0f, 0f);

            Assert.Greater(rising.tone, off.tone);
            Assert.Greater(rising.flow, off.flow);
            Assert.Greater(full.tone, rising.tone);
            Assert.Greater(full.flow, rising.flow);
            Assert.That(falling.tone, Is.GreaterThan(off.tone).And.LessThan(full.tone));
            Assert.That(falling.flow, Is.GreaterThan(off.flow).And.LessThan(full.flow));
            Assert.AreEqual(off, released, "Both layers must return to the no-retarder baseline");

            Assert.AreEqual(rising, Gains(0.5f, 150e3f), "Second ramp");
            Assert.AreEqual(full, Gains(1f, 600e3f), "Second peak");
        }
    }
}
