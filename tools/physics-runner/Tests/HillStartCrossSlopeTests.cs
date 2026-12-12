using System;
using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;

namespace PhysicsRunner.Tests
{
    public class HillStartCrossSlopeTests
    {
        [Theory]
        [InlineData(-3)]
        [InlineData(0)]
        [InlineData(3)]
        public void GroundHeightAndRaycastUseBothGrades(double crossGrade)
        {
            var ground = ScenarioRunner.BuildGround(new GroundSpec { gradePercent = 6, crossGradePercent = crossGrade });
            const double x = 4, z = 10;
            double height = (x * crossGrade + z * 6) / 100;

            Assert.Equal(height, ground.HeightAt(x, z), 12);
            Assert.True(ground.Raycast(new Vec3(x, 2, z), -Vec3.Up, 3, out var hit));
            Assert.Equal(height, hit.Point.y, 12);
            Assert.Equal(-crossGrade / 100, hit.Normal.x / hit.Normal.y, 12);
            Assert.Equal(-0.06, hit.Normal.z / hit.Normal.y, 12);
        }

        [Fact]
        public void RaisedBoxesRequireZeroCrossGrade()
        {
            var spec = new GroundSpec { crossGradePercent = 3, boxes = new[] { new BoxSpec() } };
            Assert.Throws<NotSupportedException>(() => ScenarioRunner.BuildGround(spec));
        }

        [Fact]
        public void HsaReleaseRequiresAnActiveToInactiveTransitionWithinTheWindow()
        {
            var run = new RunResult();
            run.Samples.Add(new Sample { T = 2, BrakeIn = 1 });
            run.Samples.Add(new Sample { T = 2.01, HillHoldActive = true });
            run.Samples.Add(new Sample { T = 2.02, LeftFz = 4000, RightFz = 3000, SpeedFwd = -0.1 });

            Assert.True(double.IsNaN(run.Metric("hsa_release_time_s", from: 2, to: 2.015)));
            Assert.Equal(2.02, run.Metric("hsa_release_time_s", from: 2.02));
            Assert.Equal(-0.36, run.Metric("hsa_release_speed_kmh"), 12);
            Assert.Equal(4, run.Metric("hsa_release_left_kn"));
            Assert.Equal(3, run.Metric("hsa_release_right_kn"));
        }

        [Theory]
        [InlineData(false, 0, 0, 0, 0, 0)]          // Stationary
        [InlineData(false, 1, 0, 0, 0, 0)]          // Lateral only
        [InlineData(false, 0, -0.04, -0.08, 0, 0.08)]  // Rolls back and never launches
        [InlineData(true, 0, -0.04, -0.08, 0, 0.08)]  // Same trace rotated 90 degrees
        [InlineData(true, 0, -0.08, 1, 0.08, 0.08)]    // Rolls back, then launches
        public void RollbackMetricsOnSameTrace(bool rotated, double lateral, double first, double end,
            double legacyRollback, double launchRollback)
        {
            var forward = rotated ? new Vec3(1, 0, 0) : Vec3.Forward;
            var run = new RunResult();
            run.Samples.Add(new Sample { Fwd = forward });
            run.Samples.Add(new Sample { T = 1, Pos = forward * first });
            run.Samples.Add(new Sample { T = 2, Pos = forward * end + new Vec3(lateral, 0, 0) });

            Assert.Equal(legacyRollback, run.Metric("rollback_m"), 12);
            Assert.Equal(launchRollback, run.Metric("launch_rollback_m"), 12);
        }

        [Fact]
        public void RollbackUsesStartingHeadingEvenWithoutForwardTravel()
        {
            var run = new RunResult();
            run.Samples.Add(new Sample { Fwd = Vec3.Forward, T = 2 });
            run.Samples.Add(new Sample { Pos = new Vec3(3, -1, -0.08), T = 2.01 });
            run.Samples.Add(new Sample { Pos = new Vec3(6, -2, -0.03), T = 2.02 });

            Assert.Equal(0.08, run.Metric("launch_rollback_m", from: 2), 12);
        }
    }
}
