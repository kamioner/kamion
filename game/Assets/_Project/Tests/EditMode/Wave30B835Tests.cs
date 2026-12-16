using System;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class Wave30B835Tests
    {
        // WORKING_VALUE: longitudinal bench, fixed pitch and ride height.
        const double Dt = 0.01;
        sealed class Slope : IGroundQuery
        {
            public readonly Quat Pitch;
            readonly Vec3 normal;

            public Slope(double slope)
            {
                Pitch = Quat.AngleAxis(Math.Atan(slope), Vec3.Right);
                normal = Pitch * Vec3.Up;
            }

            public bool Raycast(Vec3 origin, Vec3 direction, double maxDistance, out GroundHit hit)
            {
                hit = default;
                double dot = Vec3.Dot(direction, normal);
                if (dot >= 0) return false;
                double distance = -Vec3.Dot(origin, normal) / dot;
                if (distance < 0 || distance > maxDistance) return false;
                hit = new GroundHit { Distance = distance, Normal = normal, Point = origin + direction * distance,
                    FrictionScale = 1, RollingResistanceScale = 1 };
                return true;
            }
        }

        static (double pressure, double pull, double distance, double drag) Run(bool slow)
        {
            var data = VehicleDataAsset.LoadDefault();
            var truck = data.CreateModel();
            var trailer = data.CreateTrailer();
            var rig = new CombinationModel(truck, trailer, true);
            rig.SetCargo(CargoPresets.Create(CargoPreset.Gross40t, truck.MassProps.Mass, data.Trailer));
            Assert.AreEqual(40000, truck.TotalMass, 0.01);
            truck.InitParking(false);
            trailer.Brakes.InitSpringChambers(trailer.Group);
            var road = new Slope(-0.06);
            var forward = road.Pitch * Vec3.Forward;
            var a = new ChassisState { Rotation = road.Pitch,
                Position = road.Pitch * Vec3.Up * -truck.Group.StaticGroundOffset(1) };
            var b = new ChassisState { Rotation = road.Pitch,
                Position = a.LocalToWorld(truck.Def.fifthWheel.position) - road.Pitch * trailer.KingpinLocal };
            var axles = trailer.Group.Axles;
            var original = Array.ConvertAll(axles, ax => ax.brakeReleaseTimeConstant);
            double speed = 0, distance = 0, previousSpeed = 0, previousDrag = 0;
            double pressureAtLaunch = 0, pullAtLaunch = 0, distanceAtLaunch = 0;
            // WORKING_VALUE: 2 s hold, double the release time only from pedal lift.
            const double matchSpeed = 5;
            try
            {
                for (int i = -200; i < 1200; i++)
                {
                    if (i == 0 && slow)
                        foreach (var ax in axles) ax.brakeReleaseTimeConstant *= 2;
                    a.CenterOfMassWorld = a.LocalToWorld(truck.MassProps.CenterOfMass);
                    b.CenterOfMassWorld = b.LocalToWorld(trailer.MassProps.CenterOfMass);
                    a.LinearVelocity = b.LinearVelocity = forward * speed;
                    var input = new DriverInput { Selector = GearSelector.Drive,
                        Brake = i < 0 ? 1 : 0, Throttle = i < 0 ? 0 : 1 };
                    rig.Step(Dt, a, b, input, road);
                    double pull = Vec3.Dot(rig.FifthWheel.ForceOnTrailer, forward);
                    double drag = -Vec3.Dot(trailer.TotalForce, forward);
                    double sampleSpeed = speed;
                    speed += Dt * (Vec3.Dot(rig.TractorForce + rig.TrailerForce, forward) / truck.TotalMass
                        + Vec3.Dot(rig.Gravity, forward));
                    a.Position += forward * (speed * Dt);
                    b.Position += forward * (speed * Dt);
                    if (i >= 0) distance += speed * Dt;
                    var w = trailer.Wheels[0];
                    if (i + 1 == 150)
                    {
                        pressureAtLaunch = w.ChamberPressure;
                        pullAtLaunch = pull;
                        distanceAtLaunch = distance;
                    }

                    // Force belongs to the incoming velocity. Interpolate the first
                    // crossing so a later gear change cannot shift the comparison.
                    if (previousSpeed < matchSpeed && sampleSpeed >= matchSpeed)
                    {
                        foreach (var wheel in trailer.Wheels)
                        {
                            Assert.Less(wheel.ChamberPressure, 0.001); // WORKING_VALUE [bar]
                            Assert.AreEqual(0, wheel.BrakeTorque);
                        }
                        double fraction = (matchSpeed - previousSpeed) / (sampleSpeed - previousSpeed);
                        return (pressureAtLaunch, pullAtLaunch, distanceAtLaunch,
                            previousDrag + fraction * (drag - previousDrag));
                    }
                    previousSpeed = sampleSpeed;
                    previousDrag = drag;
                }
            }
            finally
            {
                for (int j = 0; j < axles.Length; j++) axles[j].brakeReleaseTimeConstant = original[j];
            }
            throw new InvalidOperationException("Did not reach 5 m/s on the ramp.");
        }

        [Test]
        public void SlowerTrailerRelease_IncreasesPullAndShortensLaunch_WithoutResidualDrag()
        {
            var control = Run(false);
            var delayed = Run(true);
            // WORKING_VALUE: margins at 1.5 s [bar, N, m] and at 5 m/s [N].
            Assert.Greater(delayed.pressure, control.pressure + 1);
            Assert.Greater(delayed.pull, control.pull + 5000);
            Assert.Greater(delayed.distance, 0);
            Assert.Less(delayed.distance, control.distance - 0.05);
            Assert.That(delayed.drag, Is.EqualTo(control.drag).Within(5));
        }
    }
}
