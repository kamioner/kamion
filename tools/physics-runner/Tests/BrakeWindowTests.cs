using System;
using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;

namespace PhysicsRunner.Tests
{
    public class BrakeWindowTests
    {
        // Synthetic constant deceleration to rest in ten equal time steps.
        static void AddStop(RunResult run, double start, double offset, double speed, double duration)
        {
            for (int i = 0; i <= 10; i++)
            {
                double f = i / 10.0;
                run.Samples.Add(new Sample
                {
                    T = start + duration * f,
                    Pos = new Vec3(0, 0, offset + speed * duration * (f - f * f / 2)),
                    SpeedFwd = speed * (10 - i) / 10,
                    BrakeIn = i == 0 ? 0 : 1
                });
            }
        }

        static RunResult TwoStops()
        {
            var run = new RunResult();
            AddStop(run, 0, 0, 20, 4);
            AddStop(run, 10, 100, 10, 5);
            return run;
        }

        [Theory]
        [InlineData(0, 20, 4)]
        [InlineData(10, 10, 5)]
        public void WindowMatchesIsolatedStop(double start, double speed, double duration)
        {
            var single = new RunResult();
            AddStop(single, 0, 0, speed, duration);
            var both = TwoStops();
            void Check(string metric, double expected)
            {
                double baseline = Metrics.Compute(single, metric, 0, 0);
                Assert.Equal(expected, baseline, 10);
                Assert.Equal(baseline, Metrics.Compute(both, metric, 0, start, start + duration), 10);
            }
            Check("mfdd_ms2", speed / duration);
                        Check("stop_distance_m", speed * duration / 2);
        }

        [Fact]
        public void ReleasedPedalCannotJoinTwoManoeuvres()
        {
            var run = TwoStops();
            run.Samples.RemoveRange(6, 5); // Release at half speed instead of finishing the first stop.
            foreach (string metric in new[] { "stop_distance_m", "mfdd_ms2" })
                Assert.True(double.IsNaN(Metrics.Compute(run, metric, 0, 0)));
        }

        [Theory]
        [InlineData(5, 9)]
        [InlineData(10.5, 15)]
        [InlineData(12, 15)]
        [InlineData(10, 13)]
        [InlineData(10, 14.9)]
        [InlineData(16, 0)]
        public void MissingOrTruncatedStopIsUndefined(double from, double to)
        {
            var run = TwoStops();
            Assert.True(double.IsNaN(Metrics.Compute(run, "stop_distance_m", 0, from, to)));
            Assert.True(double.IsNaN(Metrics.Compute(run, "mfdd_ms2", 0, from, to)));
        }
    }
}
