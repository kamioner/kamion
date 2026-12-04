using System;
using Game.Controls;
using Xunit;
using Xunit.Abstractions;

namespace ControlsRunner.Tests
{
    public class WheelCalibrationTests
    {
        const int Steps = 256;
        readonly ITestOutputHelper output;

        public WheelCalibrationTests(ITestOutputHelper output) => this.output = output;

        [Theory]
        [InlineData("asymmetric", -1f, 1f, 0.25f, false, 0.125f, 0f, -1f, 1f, 0.25f, 1f)]
        [InlineData("reversed", 1f, -1f, 0.25f, false, 0.125f, 0f, -1f, 1f, 0.25f, -1f)]
        [InlineData("inverted", -1f, 1f, 0.25f, true, 0.125f, 0f, -1f, 1f, 0.25f, -1f)]
        [InlineData("reversed-inverted", 1f, -1f, 2f, true, 2f, -2f, -1f, 1f, 0f, 1f)]
        [InlineData("centre-below", -1f, 1f, -2f, false, -2f, 2f, -1f, 1f, 0f, 1f)]
        [InlineData("centre-at-stop", 1f, -1f, -1f, false, 0.5f, 0.5f, -1f, 1f, 0f, -1f)]
        [InlineData("equal-stops", 0.25f, 0.25f, 2f, true, 2f, 2f, 0.25f, 1.25f, 0.75f, -1f)]
        [InlineData("wide-half", -3e38f, 3e38f, -2e38f, false, 0.125f, 0f, -3e38f, 3e38f, -2e38f, 1f)]
        [InlineData("midpoint-overflow", 2e38f, 3e38f, -1f, false, 0f, 0f, 2e38f, 3e38f, 2.5e38f, 1f)]
        [InlineData("collapsed-at-float-precision", 1e30f, 1e30f, 1e30f, false, 2f, 2f, 1e30f, 1e30f, 1e30f, 0f)]
        public void SavedCalibration_ShapesSteeringAndCombinedPedals(
            string scenario, float rawMin, float rawMax, float rawCentre, bool invert, float deadLow, float deadHigh,
            float first, float last, float neutral, float sign)
        {
            string direction = invert ? "true" : "false";
            string axis = FormattableString.Invariant(
                $"{{\"rawMin\":{rawMin:R},\"rawMax\":{rawMax:R},\"rawCentre\":{rawCentre:R},\"invert\":{direction},\"deadZoneLow\":{deadLow:R},\"deadZoneHigh\":{deadHigh:R}}}");
            var settings = WheelSettings.FromJson(
                "{\"schema\":1,\"calibrations\":[{\"profileId\":\"fixture\",\"hasSteer\":true,\"steer\":" + axis + "}]}");
            var profile = WheelProfiles.FromJson(
                "{\"profiles\":[{\"id\":\"fixture\",\"combinedPedals\":true,\"combined\":{\"control\":\"z\",\"calibration\":" + axis + "}}]}");

            var record = settings.CalibrationFor("fixture");
            var combined = profile.ById("fixture");
            Assert.NotNull(record);
            Assert.True(record.hasSteer);
            Assert.NotNull(combined);
            Assert.True(combined.combinedPedals && combined.combined.Present);
            foreach (var calibration in new[] { record.steer, combined.combined.calibration })
            {
                Assert.Equal(invert, calibration.invert);
                Assert.Equal(Math.Clamp(deadLow, 0f, 0.5f), calibration.deadZoneLow);
                Assert.Equal(Math.Clamp(deadHigh, 0f, 0.5f), calibration.deadZoneHigh);
            }

            var steering = new float[Steps + 1];
            var throttle = new float[Steps + 1];
            var brake = new float[Steps + 1];
            for (int i = 0; i <= Steps; i++)
            {
                float raw = (float)(first + ((double)last - first) * i / Steps);
                steering[i] = WheelAxisMath.Steer(raw, record.steer);
                WheelAxisMath.SplitCombined(raw, combined.combined.calibration, out throttle[i], out brake[i]);
                if (scenario == "wide-half" && i % 4 == 0)
                    output.WriteLine(FormattableString.Invariant($"curve,{raw:R},{steering[i]:R},{throttle[i]:R},{brake[i]:R}"));
            }

            Assert.Equal(0f, WheelAxisMath.Steer(neutral, record.steer));
            WheelAxisMath.SplitCombined(neutral, combined.combined.calibration, out float neutralThrottle, out float neutralBrake);
            Assert.Equal(0f, neutralThrottle);
            Assert.Equal(0f, neutralBrake);
            Assert.Equal(-sign, steering[0]);
            Assert.Equal(sign, steering[Steps]);
            Assert.Equal(Math.Max(0f, -sign), throttle[0]);
            Assert.Equal(Math.Max(0f, sign), brake[0]);
            Assert.Equal(Math.Max(0f, sign), throttle[Steps]);
            Assert.Equal(Math.Max(0f, -sign), brake[Steps]);

            for (int i = 0; i <= Steps; i++)
            {
                Assert.True(float.IsFinite(steering[i]) && float.IsFinite(throttle[i]) && float.IsFinite(brake[i]));
                Assert.InRange(steering[i], -1f, 1f);
                Assert.InRange(throttle[i], 0f, 1f);
                Assert.InRange(brake[i], 0f, 1f);
                Assert.True(throttle[i] == 0f || brake[i] == 0f);
                Assert.Equal(steering[i], throttle[i] - brake[i]);
                if (i == 0) continue;
                Assert.True(sign * (steering[i] - steering[i - 1]) >= 0f, $"steering at sample {i}");
                Assert.True(sign * (throttle[i] - throttle[i - 1]) >= 0f, $"throttle at sample {i}");
                Assert.True(sign * (brake[i] - brake[i - 1]) <= 0f, $"brake at sample {i}");
            }
        }
    }
}
