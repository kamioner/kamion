using System;
using System.IO;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    // B-077. CombinationLabTests covers laden fold/drop, KerbStrikeParityTests the mesh.
    // Exercise the complementary runner variants and record both sides of each 10 ms solve.
    public class G12ContactReplayTests
    {
        public enum Replay { Flat, KerbBox, FoldEmpty, DropEmpty }
        const float Dt = 0.01f;
        static readonly Vector3 Origin = Vector3.zero;
        SimulationMode previous;
        GameObject world;
        VehicleBody tractor;
        TrailerBody trailer;

        [SetUp]
        public void SetUp()
        {
            previous = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            world = new GameObject("B-077");
            Slab(new Vector3(0, -0.5f, 0), new Vector3(900, 1, 900), SurfaceKind.DryAsphalt);
        }

        [TearDown]
        public void TearDown()
        {
            if (tractor != null) Object.DestroyImmediate(tractor.gameObject);
            if (trailer != null) Object.DestroyImmediate(trailer.gameObject);
            Object.DestroyImmediate(world);
            Physics.simulationMode = previous;
        }

        void Slab(Vector3 center, Vector3 size, SurfaceKind surface)
        {
            var slab = new GameObject(surface.ToString());
            slab.transform.SetParent(world.transform);
            slab.transform.position = Origin + center;
            slab.AddComponent<BoxCollider>().size = size;
            slab.AddComponent<GroundSurface>().kind = surface;
        }

        void Spawn(bool drive, bool fold, bool drop)
        {
            var data = VehicleDataAsset.LoadDefault();
            var mats = GrayboxMaterials.CreateRuntime();
            tractor = GrayboxTractorBuilder.Build(data, null, mats);
            trailer = GrayboxTrailerBuilder.Build(data, null, mats);
            var start = Origin + Vector3.up * (drop ? 0.5f : 0);
            tractor.ResetPose(start, Quaternion.identity);
            trailer.Initialize(data, drive ? CargoPreset.Gross40t : CargoPreset.Empty, tractor.Model.MassProps.Mass);
            tractor.ConnectTrailer(trailer, true);
            CombinationPlacement.Tractor(tractor.Model, start, Quaternion.identity, out var p, out var q);
            tractor.SetPose(p, q);
            CombinationPlacement.Coupled(tractor.Model, p, q, trailer.Model, fold ? 30f : 0, out var tp, out var tq);
            trailer.SetPose(tp, tq);
            tractor.Model.InitParking(false);
            tractor.Input = new DriverInput { Selector = GearSelector.Drive };
            if (drive) tractor.SetMoving(42f / 3.6f, 0);
            Physics.SyncTransforms();
        }

        // SpeedController from Drivers.cs, shared by the obstacle and negative control.
        void Hold42(ref double integral)
        {
            double e = 42 / 3.6 - Math.Abs(tractor.Model.SpeedForward);
            integral = Math.Clamp(integral + e * Dt, -5, 10);
            tractor.Input.Throttle = (float)Math.Clamp(0.25 * e + 0.06 * integral, 0, 1);
            tractor.Input.Brake = (float)Math.Clamp(-0.15 * (e + 0.5), 0, 1);
            if (tractor.Input.Brake <= 0) return;
            tractor.Input.Throttle = 0;
            integral = Math.Min(0, integral);
        }

        static bool Finite(Rigidbody body)
        {
            var q = body.rotation;
            return body.worldCenterOfMass.sqrMagnitude + body.linearVelocity.sqrMagnitude +
                   body.angularVelocity.sqrMagnitude + Quaternion.Dot(q, q) < float.PositiveInfinity;
        }

        static double Energy(Rigidbody body)
        {
            Vector3 w = Quaternion.Inverse(body.rotation * body.inertiaTensorRotation) * body.angularVelocity;
            return body.mass * (9.81 * (body.worldCenterOfMass.y - Origin.y) + 0.5 * body.linearVelocity.sqrMagnitude)
                   + 0.5 * Vector3.Dot(w, Vector3.Scale(body.inertiaTensor, w));
        }

        [TestCase(Replay.Flat)]
        [TestCase(Replay.KerbBox)]
        [TestCase(Replay.FoldEmpty)]
        [TestCase(Replay.DropEmpty)]
        public void ContactWindow(Replay replay)
        {
            bool fold = replay == Replay.FoldEmpty, drop = replay == Replay.DropEmpty;
            if (replay == Replay.KerbBox)
                Slab(new Vector3(-1.75f, 0.135f, 31.5f), new Vector3(2.5f, 0.27f, 3), SurfaceKind.Concrete);
            Spawn(!fold && !drop, fold, drop);
            var a = tractor.Body;
            var b = trailer.Body;
            var fw = tractor.Combination.FifthWheel;
            var wheels = tractor.Model.Wheels;
            var unload = new int[wheels.Length];
            int steps = fold ? 1400 : 600;
            var angle = new double[steps];
            var height = new double[steps];
            int first = -1, contacts = 0, relaunch = 0, longest = 0;
            double integral = 0, peakDv = 0, peakPen = 0, error = 0, rate = 0, peakArt = 0, fz = 0;
            double energy = 0, gain = 0, jump = 0, pitch = 0, torque = 0;
            double pinMin = 0, pinMax = 0, approachJump = 0;
            bool wasAir = false;
            string dir = Environment.GetEnvironmentVariable("KAMION_PHYSICS_TEST_OUTPUT") ??
                         Path.Combine(Application.dataPath, "../../artifacts/physics/g12");
            Directory.CreateDirectory(dir);
            using var log = new StreamWriter(Path.Combine(dir, replay + ".csv"));
            log.WriteLine("step,contact,tractor_before_ms,tractor_after_ms,trailer_before_ms,trailer_after_ms,vy_before_ms,vy_after_ms,art_deg,dv_ms,tractor_road_N,cab_N");
            for (int i = 0; i < steps; i++)
            {
                if (fold)
                {
                    bool push = i >= 100 && i < 900;
                    tractor.Input = new DriverInput { Selector = GearSelector.Reverse, Throttle = push ? 0.3f : 0,
                        Brake = push ? 0 : 1, Steer = i >= 100 ? 1 : 0 };
                }
                else if (!drop) Hold42(ref integral);
                // Keep both centres near zero for the runner's 1 µm displacement check.
                // Translate the entire rig and road together, outside the measured step.
                if (!fold && !drop)
                {
                    float mid = (a.worldCenterOfMass.z + b.worldCenterOfMass.z) * 0.5f;
                    if (Math.Abs(mid) > 0.5f)
                    {
                        Vector3 shift = Vector3.forward * Mathf.Round(mid);
                        a.position -= shift;
                        b.position -= shift;
                        world.transform.position -= shift;
                        Physics.SyncTransforms();
                    }
                }
                Vector3 va = a.linearVelocity, vb = b.linearVelocity;
                Vector3 pa = a.worldCenterOfMass, pb = b.worldCenterOfMass;
                tractor.Tick(Dt);
                Physics.Simulate(Dt);
                angle[i] = fw.Articulation * MathUtil.Rad2Deg;
                double road = tractor.RoadContactForce.Magnitude, cab = fw.ContactForceOnTrailer.Magnitude;
                if (!Finite(a) || !Finite(b) || !(Math.Abs(angle[i]) + road + cab < double.PositiveInfinity))
                    Assert.Fail($"Non-finite state at {i}");
                bool air = road == 0 && trailer.RoadContactForce.SqrMagnitude == 0 &&
                    !Array.Exists(wheels, w => w.Contact) && !Array.Exists(trailer.Model.Wheels, w => w.Contact);
                bool hit = fold ? fw.ContactPoints > 0 && cab > 0 : drop ? !air : road > 0;
                if (hit && first < 0) first = i;
                if (hit) contacts++;
                double dv = Math.Max((a.linearVelocity - va).magnitude, (b.linearVelocity - vb).magnitude);
                peakDv = Math.Max(peakDv, dv);
                jump = Math.Max(jump, Math.Max((a.worldCenterOfMass - pa - a.linearVelocity * Dt).magnitude,
                    (b.worldCenterOfMass - pb - b.linearVelocity * Dt).magnitude));
                // Same unobstructed approach for both runs, up to 25 m (WORKING_VALUE).
                if (!fold && !drop && a.position.z - world.transform.position.z < 25)
                    approachJump = jump;
                error = Math.Max(error, fw.PositionError);
                peakPen = Math.Max(peakPen, fold ? fw.ContactPenetration :
                    Math.Max(tractor.RoadContactPenetration, trailer.RoadContactPenetration));
                peakArt = Math.Max(peakArt, Math.Abs(angle[i]));
                rate = Math.Max(rate, Math.Max(a.angularVelocity.magnitude, b.angularVelocity.magnitude) * MathUtil.Rad2Deg);
                log.WriteLine(FormattableString.Invariant($"{i},{(hit ? 1 : 0)},{va.magnitude:R},{a.linearVelocity.magnitude:R},{vb.magnitude:R},{b.linearVelocity.magnitude:R},{va.y:R},{a.linearVelocity.y:R},{angle[i]:R},{dv:R},{road:R},{cab:R}"));
                if (drop)
                {
                    double y = a.worldCenterOfMass.y - Origin.y, z = b.worldCenterOfMass.y - Origin.y;
                    Assert.GreaterOrEqual(Math.Min(y, z), 0.5);
                    height[i] = a.mass * y + b.mass * z;
                    double next = Energy(a) + Energy(b);
                    if (air && wasAir)
                    {
                        gain = Math.Max(gain, next - energy);
                        if (first >= 0) relaunch++;
                    }
                    energy = next;
                    wasAir = air;
                }
                else if (!fold)
                {
                    pitch = Math.Max(pitch, Math.Asin(Mathf.Clamp((a.rotation * Vector3.forward).y, -1, 1)) * MathUtil.Rad2Deg);
                    torque = Math.Max(torque, tractor.RoadContactTorque.Magnitude);
                    if (i + 1 >= 281 && i + 1 <= 287)
                    {
                        double load = fw.KingpinLoadLocal.y / 1000;
                        pinMin = i + 1 == 281 ? load : Math.Min(pinMin, load);
                        pinMax = i + 1 == 281 ? load : Math.Max(pinMax, load);
                    }
                    for (int k = 0; k < wheels.Length; k++)
                    {
                        var w = wheels[k];
                        unload[k] = !w.Contact || w.Fz < 500 ? unload[k] + 1 : 0;
                        longest = Math.Max(longest, unload[k]);
                        if (w.StaticLoad > 0) fz = Math.Max(fz, w.Fz / w.StaticLoad);
                    }
                }
            }

            Debug.Log(FormattableString.Invariant($"[G12] {replay} first={first} contacts={contacts} dv={peakDv:F6} jump={jump:E3} approachJump={approachJump:E3} pitch={pitch:F5} pin={pinMin:F4}/{pinMax:F4} pen={peakPen:F6} err={error:F6} art={peakArt:F4} Fz={fz:F4} unload={longest}"));
            Assert.LessOrEqual(error, drop ? 0.015 : 0.005);
            Assert.LessOrEqual(peakPen, fold ? 0.07 : 0.05);
            if (!drop)
            {
                Assert.LessOrEqual(peakDv, 0.35);
                // ADR 0228 absolute sanity guard. PhysX exposes float COM coordinates:
                // compare excess over the approach noise here. The double runner checks
                // the absolute 1 µm bound separately in kerb_step_27cm_42kmh_comb.
                Assert.LessOrEqual(jump, 1e-4);
                if (!fold) Assert.LessOrEqual(jump - approachJump, 1e-6, "excess over approach");
            }
            if (replay == Replay.Flat)
            {
                Assert.Greater(a.position.z - world.transform.position.z, 33);
                Assert.Zero(torque);
                Assert.Zero(peakPen);
                Assert.Zero(contacts);
                return;
            }
            Assert.Greater(first, 0);
            if (fold)
            {
                Assert.That(first, Is.InRange(51, steps - 101));
                double approach = 0, away = 0;
                for (int i = first - 50; i <= first + 100; i++)
                {
                    double delta = Math.Sign(angle[first]) * (angle[i] - angle[i - 1]);
                    if (i <= first) approach = Math.Max(approach, delta);
                    else away = Math.Max(away, -delta);
                }
                Assert.Greater(approach, 0);
                Debug.Log($"[G12] restitution={away / approach:F5} rate={rate:F4}");
                Assert.LessOrEqual(away / approach, 0.1);
                Assert.GreaterOrEqual(contacts, 100);
                Assert.LessOrEqual(peakArt, CouplingContact.FirstContactArticulationDeg(tractor.Model.Def, trailer.Model.Def) + 2.5);
                Assert.LessOrEqual(rate, 60);
            }
            else if (drop)
            {
                int bottom = first;
                for (int i = first; i <= Math.Min(steps - 1, first + 150); i++)
                    if (height[i] < height[bottom]) bottom = i;
                double apex = height[bottom], settled = height[steps - 1];
                for (int i = bottom; i <= Math.Min(steps - 1, bottom + 150); i++)
                    apex = Math.Max(apex, height[i]);
                Assert.Greater(height[0], settled);
                double rebound = (apex - settled) / (height[0] - settled);
                Debug.Log($"[G12] rebound={rebound:F5} relaunchSteps={relaunch} gainJ={gain:F4}");
                Assert.GreaterOrEqual(first, 20);
                Assert.LessOrEqual(gain, 1);
                Assert.LessOrEqual(rebound, 0.45);
                Assert.LessOrEqual(relaunch, 10);
            }
            else
            {
                // KerbParityReferenceTests, with KerbStrikeParityTests tolerances.
                Assert.Greater(torque, 0);
                Assert.Greater(peakPen, 0);
                Assert.AreEqual(48.93, pinMin, 10.0);
                Assert.AreEqual(58.23, pinMax, 10.0);
                Assert.AreEqual(3.54, pitch, 3.54 * 0.20);
                Assert.AreEqual(6.03, fz, 6.03 * 0.20);
                Assert.AreEqual(0.32, longest * Dt, 0.32 * 0.20);
                Assert.That(fz, Is.InRange(5.2, 7.5));
                Assert.LessOrEqual(longest, 50);
            }
        }
    }
}
