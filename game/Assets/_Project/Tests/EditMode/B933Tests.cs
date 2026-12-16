using System;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class B933Tests
    {
        // WORKING_VALUE: vertical test stand at rest, 100 Hz, 20 s loaded, 240 s for slow ride levelling, last second checked.
        const double Dt = 0.01;
        const int Steps = 2000, Settle = 24000, Tail = 100;
        // WORKING_VALUE: borrow the position error bound (m) from CorePhysicsTests.cs,
        // Solve_StaticVerticalLoad_TransferredToTractor. Not a measured cab specification.
        const double Epsilon = 1e-9;

        sealed class Floor : IGroundQuery
        {
            public bool Raycast(Vec3 origin, Vec3 direction, double maxDistance, out GroundHit hit)
            {
                hit = default;
                if (direction.y >= 0) return false;
                double d = -origin.y / direction.y;
                if (d < 0 || d > maxDistance) return false;
                hit = new GroundHit { Distance = d, Point = origin + direction * d,
                    Normal = Vec3.Up, FrictionScale = 1, RollingResistanceScale = 1 };
                return true;
            }
        }

        static void Advance(ref ChassisState state, double force, double mass, double gravity)
        {
            state.LinearVelocity += Vec3.Up * ((force / mass + gravity) * Dt);
            Vec3 delta = state.LinearVelocity * Dt;
            state.Position += delta;
            state.CenterOfMassWorld += delta;
        }

        [Test]
        public void LoadedReleaseSettlesLikeSoloAndRepeatedReleaseIsInert()
        {
            var data = VehicleDataAsset.LoadDefault();
            var truck = data.CreateModel();
            var trailer = data.CreateTrailer();
            var rig = new CombinationModel(truck, trailer, true);
            rig.SetCargo(CargoPresets.Create(CargoPreset.Gross40t, truck.MassProps.Mass, data.Trailer));
            var solo = new CombinationModel(data.CreateModel(), null, false);
            var road = new Floor();
            var input = new DriverInput { Brake = 1 };
            var a = new ChassisState { Rotation = Quat.Identity,
                Position = Vec3.Up * -truck.Group.StaticGroundOffset(0) };
            a.CenterOfMassWorld = a.LocalToWorld(truck.MassProps.CenterOfMass);
            var empty = a;
            var b = new ChassisState { Rotation = Quat.Identity,
                Position = a.LocalToWorld(truck.Def.fifthWheel.position) - trailer.KingpinLocal };
            b.CenterOfMassWorld = b.LocalToWorld(trailer.MassProps.CenterOfMass);
            TestContext.WriteLine("phase,step,force_N,heave_m,solo_m,vy_mps");
            void Step(string phase, int i)
            {
                rig.Step(Dt, a, b, input, road);
                solo.Step(Dt, empty, default, input, road);
                // Keep the entire initial transient and final window. Sample slow levelling at 1 Hz.
                if (i < Steps || i % Tail == 0 || i >= Settle - Tail)
                    TestContext.WriteLine(FormattableString.Invariant(
                        $"{phase},{i},{rig.FifthWheel.ForceOnTrailer.y:R},{truck.Cab.Heave:R},{solo.Tractor.Cab.Heave:R},{a.LinearVelocity.y:R}"));
                Advance(ref a, rig.TractorForce.y, truck.MassProps.Mass, rig.Gravity.y);
                Advance(ref b, rig.TrailerForce.y, trailer.Mass, rig.Gravity.y);
                Advance(ref empty, solo.TractorForce.y, solo.Tractor.MassProps.Mass, solo.Gravity.y);
            }

            for (int i = 0; i < Steps; i++) Step("loaded", i);
            Assert.Greater(rig.FifthWheel.ForceOnTrailer.y, 0);
            Assert.AreEqual(0, truck.Cab.HeaveRate, Epsilon);
            Assert.AreEqual(0, solo.Tractor.Cab.HeaveRate, Epsilon);
            trailer.SetLandingGear(true);
            Assert.IsTrue(rig.Uncouple());
            Assert.AreEqual(0, rig.FifthWheel.ForceOnTrailer.y);
            double min = 0, max = 0, tail = 0;
            for (int i = 0; i < Settle; i++)
            {
                Step("release", i);
                Assert.AreEqual(0, rig.FifthWheel.ForceOnTrailer.y);
                double delta = truck.Cab.Heave - solo.Tractor.Cab.Heave;
                min = Math.Min(min, delta);
                max = Math.Max(max, delta);
                if (i >= Settle - Tail) tail = Math.Max(tail, Math.Abs(delta));
            }
            Assert.Less(min, -Epsilon);
            Assert.Greater(max, Epsilon);
            Assert.Less(tail, Epsilon);
            Assert.IsFalse(rig.Uncouple());
            for (int i = 0; i < Tail; i++)
            {
                Step("repeat", i);
                Assert.AreEqual(solo.Tractor.Cab.Heave, truck.Cab.Heave, Epsilon);
                Assert.AreEqual(0, rig.FifthWheel.ForceOnTrailer.y);
            }
            rig.CouplingArmed = true;
            Step("capture", 0);
            Assert.IsTrue(rig.Coupled);
            trailer.SetLandingGear(false);
            for (int i = 0; i < Steps; i++) Step("reloaded", i);
            Assert.Greater(rig.FifthWheel.ForceOnTrailer.y, 0);
            Assert.AreEqual(1, rig.FifthWheel.UncouplingEvents);
            Assert.AreEqual(1, rig.FifthWheel.CouplingEvents);
        }
    }
}
