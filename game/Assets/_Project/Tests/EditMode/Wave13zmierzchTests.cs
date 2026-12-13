using Game.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Wave13zmierzchTests
    {
        // WORKING_VALUE: absolute linear RGB at unit Rec.709 luminance.
        const float Tolerance = 2e-5f;
        static readonly float[] Steps = { 0.01f, 0.0001f, 0.000001f };

        static Color Chroma(SkyModel model, Vector3 view)
        {
            Color c = model.ExposedRadiance(view);
            float y = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            Assert.That(y, Is.GreaterThan(0f));
            return c / y;
        }

        static bool Converges(float previous, float current, bool last)
        {
            return current <= Tolerance || (!last && current < previous);
        }

        [TestCase(0.5f)]
        [TestCase(-3.5f)]
        public void Horizon_LinearChannelsConvergeAcrossTwilightRamp(float boundary)
        {
            SkyModel Model(float sun) => new SkyModel(sun, 60f, 3f, 0f, 15f);
            var center = Model(boundary);
            var lower = System.Array.ConvertAll(Steps, h => Model(boundary - h));
            var upper = System.Array.ConvertAll(Steps, h => Model(boundary + h));
            var peaks = new float[Steps.Length];
            string worst = "", failure = null;
            foreach (float az in new[] { 60f, 105f, 150f, 240f })
            foreach (float el in new[] { 1f, 3f, 6f })
            {
                Vector3 view = Quaternion.Euler(-el, az, 0f) * Vector3.forward;
                Color reference = Chroma(center, view);
                Color previous = Color.white * float.MaxValue;
                for (int i = 0; i < Steps.Length; i++)
                {
                    Color a = Chroma(lower[i], view), b = Chroma(upper[i], view);
                    bool last = i == Steps.Length - 1;
                    for (int k = 0; k < 3; k++)
                    {
                        // Include the boundary itself to catch an isolated bad sample.
                        float delta = Mathf.Max(Mathf.Abs(a[k] - b[k]),
                            Mathf.Max(Mathf.Abs(a[k] - reference[k]), Mathf.Abs(b[k] - reference[k])));
                        string where = $"sun={boundary} az={az} el={el} channel={k} h={Steps[i]:G9} delta={delta:G9}";
                        if (!Converges(previous[k], delta, last) && failure == null)
                            failure = where + $" previous={previous[k]:G9}";
                        if (delta > peaks[i])
                        {
                            peaks[i] = delta;
                            if (last) worst = where;
                        }
                        previous[k] = delta;
                    }
                }
            }
            Debug.Log($"Twilight peaks={string.Join(", ", peaks)} worst={worst}");
            Assert.IsNull(failure, failure);
        }

        [Test]
        public void PersistentBlueStep_IsRejected()
        {
            // WORKING_VALUE: synthetic blue discontinuity on the upper side.
            const float jump = 0.01f;
            float previous = float.MaxValue;
            for (int i = 0; i < Steps.Length; i++)
            {
                float h = Steps[i];
                float delta = Mathf.Abs((1f + h + jump) - (1f - h));
                bool last = i == Steps.Length - 1;
                Assert.AreEqual(!last, Converges(previous, delta, last));
                previous = delta;
            }
        }
    }
}
