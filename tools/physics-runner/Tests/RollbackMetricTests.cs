using System;
using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;

namespace PhysicsRunner.Tests
{
    public class RollbackMetricTests
    {
        [Theory]
        [InlineData(0, 0, 0, 0)]       // stationary
        [InlineData(90, 0, 0, 0)]
        [InlineData(0, -0.2, -0.4, 0.4)] // rolls back throughout
        [InlineData(90, -0.2, -0.4, 0.4)]
        [InlineData(0, -0.2, 1, 0.2)] // rolls back, then pulls away
        [InlineData(90, -0.2, 1, 0.2)]
        [InlineData(0, -0.2, 0, 0.2)] // returns to the start
        [InlineData(90, -0.2, 0, 0.2)]
        [InlineData(0, 0.2, 1, 0)]    // forward motion only
        [InlineData(90, 0.2, 1, 0)]
        public void RollbackUsesStartingForwardAxis(double headingDeg, double middle, double end, double expected)
        {
            double heading = headingDeg * MathUtil.Deg2Rad;
            Vec3 forward = new Vec3(Math.Sin(heading), 0.06, Math.Cos(heading)).Normalized;
            Vec3 origin = new Vec3(3, 5, -12);
            var run = new RunResult();
            run.Samples.Add(new Sample { T = 0, Pos = origin, Fwd = forward });
            run.Samples.Add(new Sample { T = 1, Pos = origin + forward * middle, Fwd = forward });
            run.Samples.Add(new Sample { T = 2, Pos = origin + forward * end, Fwd = forward });

            Assert.Equal(expected, run.Metric("rollback_m"), 10);
        }

        [Fact]
        public void RollbackUsesPositionAndOrientationAtStartOfCheckWindow()
        {
            var run = new RunResult();
            run.Samples.Add(new Sample { T = 0, Pos = new Vec3(3, 0, 8), Fwd = Vec3.Forward });
            run.Samples.Add(new Sample { T = 1, Pos = new Vec3(3, 0, 0), Fwd = Vec3.Right });
            run.Samples.Add(new Sample { T = 2, Pos = new Vec3(2.5, 0, 1), Fwd = Vec3.Forward });
            run.Samples.Add(new Sample { T = 3, Pos = Vec3.Zero, Fwd = Vec3.Right });

            Assert.Equal(0.5, run.Metric("rollback_m", from: 1, to: 2), 10);
        }
    }
}
