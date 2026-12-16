using System.Collections.Generic;
using Game.Controls;
using NUnit.Framework;
using static Game.Controls.Wave27CombinedAxis;

namespace Game.Tests
{
    public class Wave27B724Tests
    {
        // WORKING_VALUE: all synthetic raw readings and noise thresholds below.
        const float Noise = 0.125f;
        static Dictionary<string, float> Sample(float x, float y = 0) =>
            new Dictionary<string, float> { ["x"] = x, ["y"] = y };

        [TestCase(1f, -0.5f)]
        [TestCase(-0.5f, 1f)]
        public void BothPolaritiesWithOffsetCentre(float gas, float stop)
        {
            var brake = new Dictionary<string, float> { ["y"] = Noise, ["x"] = stop };
            Assert.AreEqual(Result.Combined,
                Detect(Sample(0.25f), Sample(gas, -Noise), brake, Noise, out var binding));
            Assert.AreEqual("x", binding.control);
            Assert.IsTrue(binding.calibrated);
            Check(0.25f, 0, 0);
            Check(gas, 1, 0);
            Check(stop, 0, 1);

            void Check(float raw, float expectedGas, float expectedBrake)
            {
                WheelAxisMath.SplitCombined(raw, binding.calibration, out float g, out float b);
                Assert.AreEqual(expectedGas, g);
                Assert.AreEqual(expectedBrake, b);
            }
        }

        [Test]
        public void OppositeChangesOnDifferentControlsAreIndependent()
        {
            Assert.AreEqual(Result.Independent,
                Detect(Sample(0), Sample(1), Sample(0, -1), Noise, out var binding));
            Assert.IsNull(binding);
        }

        [TestCase(0, -1)]
        [TestCase(1, 0)]
        [TestCase(0.125f, -0.0625f)]
        [TestCase(1, 0.5f)]
        [TestCase(float.NaN, -1)]
        [TestCase(1, float.NegativeInfinity)]
        public void InsufficientEvidence(float gas, float stop)
        {
            Assert.AreEqual(Result.Inconclusive,
                Detect(Sample(0), Sample(gas), Sample(stop), Noise, out var binding));
            Assert.IsNull(binding);
        }

        [Test]
        public void RejectsMissingOrAmbiguousControls()
        {
            var missing = new Dictionary<string, float> { ["x"] = -1 };
            foreach (var brake in new[] { null, missing, Sample(-1, 1) })
            {
                Assert.AreEqual(Result.Inconclusive,
                    Detect(Sample(0), Sample(1), brake, Noise, out var binding));
                Assert.IsNull(binding);
            }
        }
    }
}
