using System;
using System.Linq;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class B934Tests
    {
        // WORKING_VALUE: flat rig, fixed ride height and imposed steady braking slip.
        const double Dt = 0.01, Speed = 15, Slip = 0.15;

        sealed class Road : IGroundQuery
        {
            public double Boundary;
            public bool WetAhead;

            public bool Raycast(Vec3 origin, Vec3 direction, double maxDistance, out GroundHit hit)
            {
                hit = default;
                if (direction.y >= 0) return false;
                double d = -origin.y / direction.y;
                if (d < 0 || d > maxDistance) return false;
                var point = origin + direction * d;
                var surface = SurfaceTable.Get((point.z > Boundary) == WetAhead
                    ? SurfaceKind.WetAsphalt : SurfaceKind.DryAsphalt);
                hit = new GroundHit { Point = point, Normal = Vec3.Up, Distance = d,
                    FrictionScale = surface.Friction, RollingResistanceScale = surface.RollingResistance,
                    SurfaceId = surface.Id };
                return true;
            }
        }

        static ChassisState Pose(double z, WheelGroup group, Vec3 com, int sign)
        {
            var state = new ChassisState { Rotation = Quat.Identity,
                Position = new Vec3(0, -group.StaticGroundOffset(0), z),
                LinearVelocity = Vec3.Forward * (sign * Speed) };
            state.CenterOfMassWorld = state.LocalToWorld(com);
            return state;
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void BrakingAcrossWetBoundary(int sign)
        {
            var data = VehicleDataAsset.LoadDefault();
            var truck = data.CreateModel();
            var trailer = data.CreateTrailer();
            double pin = truck.Def.fifthWheel.position.z;
            var positions = truck.Group.Axles.Select(a => a.positionZ)
                .Concat(trailer.Group.Axles.Select(a => pin + a.positionZ)).ToArray();
            var dry = new double[positions.Length];
            var load = new double[positions.Length];
            TestContext.WriteLine("WORKING_VALUE sign wetAhead wetCount axle wet Fz_N kappa Fx_N");
            foreach (bool ahead in new[] { true, false })
            for (int count = 0; count <= positions.Length; count++)
            {
                int cut = ahead ? count : positions.Length - count;
                double edge = cut == 0 ? double.PositiveInfinity : cut == positions.Length
                    ? double.NegativeInfinity : (positions[cut - 1] + positions[cut]) / 2;
                var road = new Road { Boundary = edge, WetAhead = ahead };
                truck = data.CreateModel();
                trailer = data.CreateTrailer();
                var rig = new CombinationModel(truck, trailer, true);
                rig.Step(Dt, Pose(0, truck.Group, truck.MassProps.CenterOfMass, sign),
                    Pose(pin, trailer.Group, trailer.MassProps.CenterOfMass, sign),
                    new DriverInput { Brake = 1 }, road);

                // Keep contacts from Step. Reset spin and tread strain before one normal
                // solver substep so different friction cannot feed back into slip.
                int axle = 0;
                foreach (var group in new[] { truck.Group, trailer.Group })
                {
                    group.ClearAccumulators();
                    double kappa = -sign * Slip;
                    foreach (var w in group.Wheels)
                    {
                        w.Omega = sign * Speed * (1 - Slip) / w.RollingRadius;
                        w.Ux = kappa * w.Tire.Def.relaxationLengthX;
                        w.Uy = 0;
                    }
                    group.TireAndSpinSubstep(Dt / (group == truck.Group ? truck.Settings : trailer.Settings).substeps);
                    foreach (var pair in group.Wheels.GroupBy(w => w.AxleIndex))
                    {
                        bool wet = ahead ? axle < cut : axle >= cut;
                        var surface = SurfaceTable.Get(wet ? SurfaceKind.WetAsphalt : SurfaceKind.DryAsphalt);
                        foreach (var w in pair)
                        {
                            Assert.Greater(w.Fz, 0, w.Name);
                            Assert.AreEqual(surface.Friction, w.FrictionScale, w.Name);
                            Assert.AreEqual(kappa, w.SlipRatio, 1e-10, w.Name);
                            w.Tire.CombinedForces(w.Fz, w.TireCount, surface.Friction, kappa, 0,
                                out double expected, out _, out _);
                            Assert.AreEqual(expected, w.Fx, 1e-6, w.Name);
                        }
                        double fz = pair.Sum(w => w.Fz), fx = pair.Sum(w => w.Fx);
                        if (ahead && count == 0) { dry[axle] = fx; load[axle] = fz; }
                        Assert.AreEqual(load[axle], fz, 1e-6);
                        Assert.Less(sign * fx, 0);
                        if (wet) Assert.Less(Math.Abs(fx), Math.Abs(dry[axle]));
                        else Assert.AreEqual(dry[axle], fx, 1e-6);
                        TestContext.WriteLine(FormattableString.Invariant(
                            $"{sign} {ahead} {count} {axle} {wet} {fz:F6} {pair.First().SlipRatio:F6} {fx:F6}"));
                        axle++;
                    }
                }
                Assert.AreEqual(positions.Length, axle);
            }
        }
    }
}
