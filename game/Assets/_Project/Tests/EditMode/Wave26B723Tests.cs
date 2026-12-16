using System;
using Game.Controls;
using NUnit.Framework;

namespace Game.Tests
{
    public class Wave26B723Tests
    {
        // WORKING_VALUE: synthetic PC pedal travel, no dead zones or hardware measurements.
        static readonly float[] Travel = { 0f, .25f, .5f, .75f, 1f, .75f, .5f, .25f, 0f };

        [TestCase(0f, 1f)]
        [TestCase(1f, 0f)]
        public void Covers_RejectsStationaryAndShortTravel(float released, float pressed)
        {
            var capture = new AxisCalibrator();
            capture.Observe(released);
            capture.Observe(released);
            Assert.IsFalse(capture.Covers(1f), "Stationary samples cannot establish polarity");
            capture.Observe((released + pressed) / 2f);
            capture.Observe(released);
            Assert.IsFalse(capture.Covers(1f), "Half travel cannot establish full range");
        }

        static float[] Replay(float released, float pressed)
        {
            var raw = Array.ConvertAll(Travel, t => released + t * (pressed - released));
            var capture = new AxisCalibrator();
            foreach (float sample in raw)
                capture.Observe(sample);

            Assert.IsTrue(capture.Covers(1f));
            var learned = capture.ToPedal(raw[0], 0f, 0f);
            var manual = AxisCalibration.Pedal(released, pressed);
            Assert.AreEqual(released, learned.rawMin);
            Assert.AreEqual(pressed, learned.rawMax);

            var values = new float[raw.Length];
            for (int i = 0; i < raw.Length; i++)
            {
                values[i] = WheelAxisMath.Pedal(raw[i], learned);
                Assert.AreEqual(WheelAxisMath.Pedal(raw[i], manual), values[i], $"Manual at {i}");
                Assert.AreEqual(Travel[i], values[i], $"Released={released}, sample={i}");
                if (i > 0)
                    Assert.AreEqual(Math.Sign(Travel[i] - Travel[i - 1]),
                        Math.Sign(values[i] - values[i - 1]), $"Direction at {i}");
            }
            return values;
        }

        [Test]
        public void MirroredPedals_ReturnToZeroAfterFullPress()
        {
            var up = Replay(0f, 1f);
            var down = Replay(1f, 0f);
            for (int i = 0; i < Travel.Length; i++)
                Assert.AreEqual(up[i], down[i], $"Mirror at {i}");
        }
    }
}
