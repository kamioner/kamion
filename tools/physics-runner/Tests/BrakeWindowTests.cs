using System;
using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;
using Xunit.Abstractions;

namespace PhysicsRunner.Tests
{
    public class BrakeWindowTests
    {
        readonly ITestOutputHelper output;

        public BrakeWindowTests(ITestOutputHelper output) => this.output = output;

        [Theory]
        [InlineData(0, 0, 25, 2)]
        [InlineData(0, 5, 25, 2)]
        [InlineData(9, 14, 50, 4)]
        [InlineData(9.5, 14, 50, 4)] // The onset sample is exactly at the start.
        [InlineData(9, 0, 50, 4)]
        [InlineData(9, 13.5, double.NaN, double.NaN)] // MFDD has reached 0.1 v0, but the vehicle is still moving.
        [InlineData(9, 13.99, double.NaN, double.NaN)] // The next sample is the stop, outside the window.
        [InlineData(9.51, 14, double.NaN, double.NaN)] // The pedal was already applied when the window opened.
        [InlineData(5.5, 9.49, double.NaN, double.NaN)] // The next pedal onset falls just outside the window.
        [InlineData(14.1, 0, double.NaN, double.NaN)]
        public void MeasuresOnlyACompleteStopInTheWindow(double from, double to, double distance, double mfdd)
        {
            var run = TwoStops();
            var actualDistance = run.Metric("stop_distance_m", from: from, to: to);
            var actualMfdd = run.Metric("mfdd_ms2", from: from, to: to);
            output.WriteLine(FormattableString.Invariant(
                $"from={from},to={to},distance={actualDistance},mfdd={actualMfdd}"));
            Assert.Equal(distance, actualDistance, 9);
            Assert.Equal(mfdd, actualMfdd, 9);
        }

        [Fact]
        public void DoesNotUseTheNextPedalApplicationToCompleteTheFirstStop()
        {
            var run = TwoStops();
            var firstStop = run.Samples[10];
            firstStop.SpeedFwd = 1;
            run.Samples[10] = firstStop;
            Assert.True(double.IsNaN(run.Metric("stop_distance_m")));
            Assert.True(double.IsNaN(run.Metric("mfdd_ms2")));
        }

        static RunResult TwoStops()
        {
            var run = new RunResult { Dt = 0.5, SampleDt = 0.5 };
            for (int step = 0; step <= 28; step++)
            {
                double t = step * run.SampleDt;
                var (z, speed, pedal) = t <= 5
                    ? (10 * t - t * t, 10 - 2 * t, t > 0 ? 1 : 0)
                    : t <= 9
                        ? (25 + 2.5 * (t - 5) * (t - 5), 5 * (t - 5), 0)
                        : (65 + 20 * (t - 9) - 2 * (t - 9) * (t - 9), 20 - 4 * (t - 9), 1);
                run.Samples.Add(new Sample { T = t, Pos = new Vec3(0, 0, z), SpeedFwd = speed, BrakeIn = pedal });
            }
            return run;
        }
    }
}
