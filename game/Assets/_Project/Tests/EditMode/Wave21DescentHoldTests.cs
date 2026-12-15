using System;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class Wave21DescentHoldTests
    {
        // WORKING_VALUE: longitudinal rig, fixed ride height and pitch, no trailer drag forces.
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

        static (int gaps, int shifts, int up) Run(CargoPreset preset, bool hold, bool protection)
        {
            var data = VehicleDataAsset.LoadDefault();
            var truck = data.CreateModel();
            var trailer = data.CreateTrailer();
            var rig = new CombinationModel(truck, trailer, true);
            rig.SetCargo(CargoPresets.Create(preset, truck.MassProps.Mass, data.Trailer));
            truck.TowedMass = trailer.Mass;
            truck.TrailerConnected = true;
            if (preset == CargoPreset.Gross40t) Assert.AreEqual(40000, truck.TotalMass, 0.01);

            var road = new Slope(protection ? 0.16 : 0.035);
            var forward = road.Pitch * Vec3.Forward;
            var state = new ChassisState { Rotation = road.Pitch,
                Position = road.Pitch * Vec3.Up * -truck.Group.StaticGroundOffset(1) };
            state.CenterOfMassWorld = state.LocalToWorld(truck.MassProps.CenterOfMass);
            var input = new DriverInput { Selector = GearSelector.Drive, RetarderLever = 1 };
            int gear = protection ? 9 : 10;
            double initialRpm = protection ? 2100 : 1450;
            double speed = initialRpm * MathUtil.RpmToRadS * truck.WheelRadiusRef /
                (truck.Amt.GearRatio(gear) * truck.Def.driveline.finalDriveRatio);
            truck.InitParking(false);
            truck.InitializeMoving(speed, gear);
            int gaps = 0, up = 0;
            bool previousBraking = false, braking = false, interrupted = false, recovered = false;
            TestContext.WriteLine($"WORKING_VALUE {preset} kg={truck.TotalMass} hold={hold} protection={protection}");
            TestContext.WriteLine("step gear rpm engineBrakeNm clutchNm state hold gap");
            for (int i = 0; i < (protection ? 500 : 2000); i++)
            {
                state.LinearVelocity = forward * speed;
                var command = DescentHold.Apply(input, truck, hold);
                var amt = truck.Amt;
                int before = amt.ShiftCount;
                truck.Step(Dt, state, command, road);
                speed += Dt * Vec3.Dot(forward, truck.Gravity + truck.TotalForce / truck.TotalMass);
                if (amt.ShiftCount > before && amt.TargetGear > amt.Gear)
                {
                    Assert.IsFalse(command.ManualMode);
                    up++;
                }
                // Sync braking on a disconnected engine does not retard the truck.
                bool gap = !(truck.Engine.EngineBrakeTorque > 0 && truck.ClutchTorque < 0 && amt.TotalRatio > 0);
                if (gap) gaps++;
                if (gap && braking && up > 0) interrupted = true;
                if (!gap && interrupted) recovered = true;
                braking |= !gap;
                if (i % 20 == 0 || gap == previousBraking || before != amt.ShiftCount)
                    TestContext.WriteLine(FormattableString.Invariant(
                        $"{i} {amt.Gear} {truck.Engine.Rpm:F1} {truck.Engine.EngineBrakeTorque:F2} {truck.ClutchTorque:F2} {amt.State} {command.ManualMode} {gap}"));
                previousBraking = !gap;
            }
            TestContext.WriteLine($"gaps={gaps} dt={Dt} shifts={truck.Amt.ShiftCount} up={up}");
            Assert.IsTrue(braking);
            if (protection) Assert.IsTrue(recovered, "Expected braking, protective interruption and recovery");
            return (gaps, truck.Amt.ShiftCount, up);
        }

        [Test]
        public void AboveBrakingCeilingForcesUpshiftEvenWithHold()
        {
            var truck = VehicleDataAsset.LoadDefault().CreateModel();
            var amt = truck.Amt;
            const int gear = 9;
            double omega = (amt.Def.engineBrakeUpshiftRpm + 1) * MathUtil.RpmToRadS;
            double axle = omega / (amt.GearRatio(gear) * truck.Def.driveline.finalDriveRatio);
            truck.InitializeMoving(axle * truck.WheelRadiusRef, gear);
            var input = new DriverInput { Selector = GearSelector.Drive, RetarderLever = 1 };
            var command = DescentHold.Apply(input, truck, true);
            Assert.IsFalse(command.ManualMode);
            amt.EngineBrakeRequest = true;
            amt.Update(Dt, command, axle * truck.WheelRadiusRef, axle, truck.Engine,
                truck.TotalMass, -0.16, truck.WheelRadiusRef);
            Assert.Greater(amt.TargetGear, gear);
            Assert.AreEqual(AmtState.ShiftTorqueRamp, amt.State);
        }
        [TestCase(CargoPreset.Empty)]
        [TestCase(CargoPreset.Gross40t)]
        public void OptionalChanges(CargoPreset preset)
        {
            var baseline = Run(preset, false, false);
            var held = Run(preset, true, false);
            Assert.Less(held.shifts - held.up, baseline.shifts - baseline.up);
            Assert.Less(held.gaps, baseline.gaps);
        }

        [TestCase(CargoPreset.Empty)]
        [TestCase(CargoPreset.Gross40t)]
        public void Protection(CargoPreset preset)
        {
            var baseline = Run(preset, false, true);
            var held = Run(preset, true, true);
            Assert.Greater(held.up, 0);
            Assert.AreEqual(baseline, held);
        }
    }
}
