using System;
using Game.Core;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    [NonParallelizable]
    public sealed class Wave29B837Tests
    {
        // WORKING_VALUE: fixed-speed rig, +X right, +Z forward. Only local rain varies.
        const double Dt = 0.01, Speed = 20, BrakeFraction = 0.62;
        const int Steps = 20;

        static Collider Strip(GameObject root, int side)
        {
            var strip = new GameObject("B837");
            strip.transform.SetParent(root.transform, false);
            strip.transform.localPosition = new Vector3(side * 2, -0.5f, 0);
            strip.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;
            var box = strip.AddComponent<BoxCollider>();
            box.size = new Vector3(4, 1, 24);
            return box;
        }

        [Test]
        public void WetShoulderReversesBrakeYawWhenMirrored()
        {
            float previous = RoadWetness.Value;
            var root = new GameObject("B837 rig");
            try
            {
                RoadWetness.Set(0);
                var left = Strip(root, -1);
                var right = Strip(root, 1);
                Physics.SyncTransforms();
                var ground = new UnityGroundQuery(UnityGroundQuery.ResolveVehicleLayer());
                var rain = new RainTransition(8, 20, 1);
                var data = VehicleDataAsset.LoadDefault();
                double[] loads = null;

                (double l, double r, double yaw, double slipL, double slipR) Run(bool wetL, bool wetR)
                {
                    ground.SetLocalRain(left, wetL ? rain : null);
                    ground.SetLocalRain(right, wetR ? rain : null);
                    var truck = data.CreateModel();
                    var group = truck.Group;
                    var state = new ChassisState { Rotation = Quat.Identity, LinearVelocity = Vec3.Forward * Speed,
                        Position = Vec3.Up * -group.StaticGroundOffset(1) };
                    state.CenterOfMassWorld = state.LocalToWorld(truck.MassProps.CenterOfMass);
                    group.UpdateContacts(Dt, state, Vec3.Up, ground, null);
                    var wheels = group.Wheels;
                    loads ??= Array.ConvertAll(wheels, w => w.Fz);
                    int n = truck.Settings.substeps;
                    TestContext.WriteLine(FormattableString.Invariant(
                        $"B837 wetL={wetL} wetR={wetR} v={Speed} dt={Dt} substeps={n} steps={Steps}"));
                    for (int i = 0; i < wheels.Length; i++)
                    {
                        var w = wheels[i];
                        Assert.That(w.Contact && w.Fz > 0, Is.True, w.Name);
                        Assert.That(w.Fz, Is.EqualTo(loads[i]));
                        bool wet = w.ContactPoint.x < 0 ? wetL : wetR;
                        Assert.That(w.FrictionScale, Is.EqualTo(SurfaceTable.Get(
                            wet ? SurfaceKind.WetAsphalt : SurfaceKind.DryAsphalt).Friction));
                        w.Omega = Speed / w.RollingRadius;
                        w.BrakeTorque = BrakeFraction * w.Fz * w.RollingRadius;
                    }

                    var forces = new AppliedForce[wheels.Length];
                    Vec3 force = Vec3.Zero, torque = Vec3.Zero;
                    int count = 0;
                    group.ClearAccumulators();
                    for (int i = 0; i < Steps * n; i++)
                    {
                        group.TireAndSpinSubstep(Dt / n);
                        group.SolveBrakes(Dt / n);
                    }
                    group.AssembleForces(Steps * n, state, forces, ref count, ref force, ref torque);
                    Assert.That(count, Is.EqualTo(wheels.Length));
                    double l = 0, r = 0, slipL = 0, slipR = 0;
                    for (int i = 0; i < count; i++)
                    {
                        var w = wheels[i];
                        double f = forces[i].Force.z;
                        if (forces[i].Point.x < 0) { l += f; slipL += w.KinematicSlip; }
                        else { r += f; slipR += w.KinematicSlip; }
                        TestContext.WriteLine(FormattableString.Invariant(
                            $"B837 {w.Name} x={forces[i].Point.x:R} load_N={w.Fz:R} brake_Nm={w.BrakeTorque:R} grip={w.FrictionScale:R} Fz_world_N={f:R} slip={w.KinematicSlip:R}"));
                    }
                    TestContext.WriteLine(FormattableString.Invariant(
                        $"B837 mean_L_N={l:R} mean_R_N={r:R} mean_My_Nm={torque.y:R}"));
                    Assert.That(l, Is.LessThan(0));
                    Assert.That(r, Is.LessThan(0));
                    return (l, r, torque.y, slipL, slipR);
                }

                var dry = Run(false, false);
                var wet = Run(true, true);
                var a = Run(true, false);
                var b = Run(false, true);
                double tolerance = Math.Max(Math.Abs(dry.yaw), Math.Abs(wet.yaw));
                TestContext.WriteLine(FormattableString.Invariant($"B837 control_Nm={tolerance:R}"));
                // My = -x * Fz_world. A stronger right brake gives positive yaw.
                Assert.That(a.l, Is.GreaterThan(a.r));
                Assert.That(b.r, Is.GreaterThan(b.l));
                Assert.That(a.slipL, Is.LessThan(a.slipR));
                Assert.That(b.slipR, Is.LessThan(b.slipL));
                Assert.That(a.yaw, Is.GreaterThan(tolerance));
                Assert.That(b.yaw, Is.LessThan(-tolerance));
                // WORKING_VALUE: symmetric residual must be below 1% of either signal.
                Assert.That(tolerance, Is.LessThan(0.01 * Math.Min(a.yaw, -b.yaw)));
            }
            finally
            {
                RoadWetness.Set(previous);
                UnityEngine.Object.DestroyImmediate(root);
            }
            Assert.That(RoadWetness.Value, Is.EqualTo(previous));
        }
    }
}
