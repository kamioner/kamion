using System;
using System.Linq;
using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;

namespace PhysicsRunner.Tests
{
    public class SplitBrakeTests
    {
        [Theory]
        [InlineData(-1.0, 0, "wet_asphalt")]
        [InlineData(0.0, 0, "dry_asphalt")]
        [InlineData(1.0, 0, "dry_asphalt")]
        [InlineData(-1.0, 3, "wet_asphalt")]
        [InlineData(1.0, 3, "dry_asphalt")]
        public void SplitPlane_SelectsSurfaceAtHitWithoutChangingGeometry(double hitX, double crossGrade, string surfaceName)
        {
            var split = ScenarioRunner.BuildGround(new GroundSpec
            {
                surface = "wet_asphalt", positiveXSurface = "dry_asphalt", crossGradePercent = crossGrade
            });
            var uniform = ScenarioRunner.BuildGround(new GroundSpec { surface = "wet_asphalt", crossGradePercent = crossGrade });
            double height = hitX * crossGrade / 100;
            var dir = new Vec3(1, -1, 0).Normalized;
            var origin = new Vec3(hitX - 2, 2 + height, 0);
            Assert.True(split.Raycast(origin, dir, 10, out var hit));
            Assert.True(uniform.Raycast(origin, dir, 10, out var control));
            Assert.Equal(height, split.HeightAt(hitX, 0), 12);
            Assert.Equal(control.Point, hit.Point);
            Assert.Equal(control.Normal, hit.Normal);
            Assert.Equal(control.Distance, hit.Distance);
            var surface = SurfaceProps.FromName(surfaceName);
            Assert.Equal(surface.Id, hit.SurfaceId);
            Assert.Equal(surface.Friction, hit.FrictionScale);
            Assert.Equal(surface.RollingResistance, hit.RollingResistanceScale);
        }

        [Theory]
        [InlineData("empty")]
        [InlineData("laden40")]
        public void SplitBrake_MirrorsPathAndStopsBetweenUniformControls(string load)
        {
            var dry = ScenarioRunner.Run(Suites.Find($"brake_80_0_dry_abs_comb@{load}"));
            var wet = ScenarioRunner.Run(Suites.Find($"brake_80_0_wet_abs_comb@{load}"));
            var left = ScenarioRunner.Run(Suites.Find($"brake_80_0_split_wet_left_abs_comb@{load}"));
            var right = ScenarioRunner.Run(Suites.Find($"brake_80_0_split_wet_right_abs_comb@{load}"));
            double leftDistance = left.Metric("stop_distance_m");
            double rightDistance = right.Metric("stop_distance_m");
            Assert.InRange(leftDistance, dry.Metric("stop_distance_m"), wet.Metric("stop_distance_m"));
            Assert.InRange(rightDistance, dry.Metric("stop_distance_m"), wet.Metric("stop_distance_m"));
            // WORKING_VALUE tolerances: compare the mirror across host runtimes, not to an absolute safety limit.
            const double mirrorPositionM = 0.02;
            const double mirrorAngleDeg = 0.1;
            Assert.InRange(Math.Abs(leftDistance - rightDistance), 0, mirrorPositionM);
            var leftStop = left.Samples.First(IsStop);
            var rightStop = right.Samples.First(IsStop);
            Assert.True(leftStop.Pos.x > 0 && rightStop.Pos.x < 0, "Tractor should finish toward the dry half");
            Assert.True(leftStop.TrailerPos.x > 0 && rightStop.TrailerPos.x < 0, "Trailer should finish toward the dry half");
            foreach (var (a, b) in left.Samples.Zip(right.Samples).TakeWhile(pair => pair.First.T <= leftStop.T))
            {
                Assert.InRange(Math.Abs(a.Pos.x + b.Pos.x), 0, mirrorPositionM);
                Assert.InRange(Math.Abs(a.TrailerPos.x + b.TrailerPos.x), 0, mirrorPositionM);
                Assert.InRange(Math.Abs(a.Articulation + b.Articulation) * MathUtil.Rad2Deg, 0, mirrorAngleDeg);
            }
        }

        static bool IsStop(Sample sample) => sample.BrakeIn > 0.05 && Math.Abs(sample.SpeedFwd) < 0.05;
    }
}
