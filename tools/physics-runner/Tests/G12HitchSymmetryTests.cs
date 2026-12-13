using System;
using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;
using Xunit.Abstractions;

namespace PhysicsRunner.Tests
{
    public class G12HitchSymmetryTests
    {
        readonly ITestOutputHelper _out;
        public G12HitchSymmetryTests(ITestOutputHelper output) { _out = output; }

        [Theory]
        [InlineData(-0.1)]
        [InlineData(0.1)]
        public void AngularStop_RestoringTorqueMirrorsAcrossSides(double offsetDeg)
        {
            var def = ScenarioRunner.Defs.Vehicles["tractor_4x2_generic"].fifthWheel;
            const double dt = 0.01;
            // WORKING_VALUE: probe below the rebound cap with both directions still loaded outside the stop.
            const double speedDegS = 0.05;
            double angle = def.yawLimitDeg + offsetDeg;
            var a = new ChassisState { Rotation = Quat.Identity };
            var ma = Props(1e9);
            var mb = Props(8000);

            double StopTorque(int side, double rate)
            {
                // Both anchors at the centres of mass. Trailer yaw is opposite to articulation.
                var b = new ChassisState
                {
                    Rotation = Quat.AngleAxis(-side * angle * MathUtil.Deg2Rad, Vec3.Up),
                    AngularVelocity = Vec3.Up * (-side * rate * MathUtil.Deg2Rad)
                };
                var fw = new FifthWheel(def) { Coupled = true };
                fw.Solve(dt, a, ma, Vec3.Zero, Vec3.Zero, Vec3.Zero,
                    b, mb, Vec3.Zero, Vec3.Zero, Vec3.Zero, Vec3.Zero);
                Assert.Equal(side * angle, fw.Articulation * MathUtil.Rad2Deg, 6);
                // Only the yaw constraint, excluding plate friction.
                double torque = fw.ImpYawStop * fw.AxisYaw.y / dt;
                if (offsetDeg < 0) Assert.Equal(0.0, torque);
                else Assert.True(side * torque > 0);
                return torque;
            }

            double Restoring(int side)
            {
                double outward = StopTorque(side, speedDegS);
                double inward = StopTorque(side, -speedDegS);
                double mean = (outward + inward) / 2;
                _out.WriteLine($"{side * angle:F2} deg: outward {outward:F6}, inward {inward:F6}, mean {mean:F6} Nm");
                if (offsetDeg > 0) Assert.True(side * (outward - inward) > 0);
                // Cancel the rate-dependent term and check the solver did not clip either sample.
                AssertClose(StopTorque(side, 0), mean);
                return mean;
            }

            AssertClose(Restoring(1), -Restoring(-1));
        }

        static void AssertClose(double expected, double actual) =>
            Assert.InRange(Math.Abs(expected - actual), 0, 1e-6 * Math.Abs(expected) + 1e-6);

        static MassProperties Props(double mass) => new MassProperties
        {
            Mass = mass,
            Inertia = Mat3.Diagonal(mass * 100, mass * 100, mass * 100)
        };
    }
}
