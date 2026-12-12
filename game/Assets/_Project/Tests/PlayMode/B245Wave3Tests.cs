using System;
using System.IO;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class B245Wave3Tests
    {
        // WORKING_VALUE geometry and limits from launch_6pct_cross_slope_*.json.
        [TestCase("zero", 0)]
        [TestCase("rise_left", -3)]
        [TestCase("rise_right", 3)]
        public void Launch(string variant, int crossPercent)
        {
            var previous = Physics.simulationMode;
            var world = new GameObject("B245");
            VehicleBody tractor = null;
            TrailerBody trailer = null;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                var origin = new Vector3(0, -500, 0);
                var normal = new Vector3(-crossPercent / 100f, 1, -0.06f).normalized;
                var slope = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, normal), normal);
                var slab = world.AddComponent<BoxCollider>();
                slab.size = new Vector3(120, 1, 400);
                slab.center = Vector3.down * 0.5f;
                world.transform.SetPositionAndRotation(origin, slope);
                world.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;
                Physics.SyncTransforms();

                var data = VehicleDataAsset.LoadDefault();
                var mats = GrayboxMaterials.CreateRuntime();
                tractor = GrayboxTractorBuilder.Build(data, null, mats);
                trailer = GrayboxTrailerBuilder.Build(data, null, mats);
                tractor.ResetPose(origin, slope);
                var model = tractor.Model;
                trailer.Initialize(data, CargoPreset.Gross40t, model.MassProps.Mass);
                tractor.ConnectTrailer(trailer, true);
                CombinationPlacement.Tractor(model, origin, slope, out var p, out var q);
                tractor.SetPose(p, q);
                CombinationPlacement.Coupled(model, p, q, trailer.Model, 0, out var tp, out var tq);
                trailer.SetPose(tp, tq);
                Physics.SyncTransforms();
                model.InitParking(false);
                Assert.AreEqual(40000, model.MassProps.Mass + trailer.Model.MassProps.Mass, 1);

                string dir = Environment.GetEnvironmentVariable("B245_TRACE");
                using var csv = string.IsNullOrEmpty(dir) ? null :
                    File.CreateText(Path.Combine(dir, "play-" + variant + ".csv"));
                csv?.WriteLine("step,hsa,left_kN,right_kN,kmh,forward_m,lateral_m");
                var heading = Vector3.zero;
                var start = origin;
                bool held = false, stalled = false;
                int release = 0;
                double left = 0, right = 0, speed = 0, rollback = 0, lateral = 0;
                double minimum = double.PositiveInfinity;
                for (int step = 1; step <= 1000; step++)
                {
                    tractor.Input = new DriverInput
                    {
                        Selector = GearSelector.Drive, Brake = step <= 200 ? 1 : 0,
                        Throttle = step <= 200 ? 0 : 1, ParkingBrake = false
                    };
                    tractor.Tick(0.01f);
                    Physics.Simulate(0.01f);
                    if (step == 1)
                        heading = Vector3.ProjectOnPlane(tractor.Body.rotation * Vector3.forward, Vector3.up).normalized;
                    if (step == 200) start = tractor.Body.position;
                    var delta = tractor.Body.position - start;
                    double z = Vector3.Dot(delta, heading);
                    lateral = Vector3.Dot(delta, Vector3.Cross(Vector3.up, heading));
                    double l = 0, r = 0;
                    AddLoads(model.Wheels, ref l, ref r);
                    AddLoads(trailer.Model.Wheels, ref l, ref r);
                    double v = model.SpeedForward * 3.6;
                    bool active = model.HillHoldActive;
                    if (step > 200 && held && !active && release == 0)
                    {
                        release = step;
                        left = l;
                        right = r;
                        speed = v;
                    }
                    held = active;
                    stalled |= model.Engine.Stalled;
                    if (step >= 200) rollback = Math.Max(rollback, -z);
                    if (step >= 800) minimum = Math.Min(minimum, v);
                    csv?.WriteLine(FormattableString.Invariant($"{step},{(active ? 1 : 0)},{l:R},{r:R},{v:R},{z:R},{lateral:R}"));
                }
                Debug.Log($"B245 {variant} release={release} L/R={left}/{right} kN v={speed} km/h rollback={rollback} m lateral={lateral} m min={minimum} km/h");
                Assert.IsTrue(tractor.Coupled);
                Assert.IsFalse(stalled);
                Assert.That(release, Is.InRange(201, 402));
                Assert.That(speed, Is.InRange(-0.5, 3.7));
                Assert.GreaterOrEqual(Math.Min(left, right), 1);
                if (crossPercent == 0) Assert.LessOrEqual(Math.Abs(left - right), 1);
                else Assert.GreaterOrEqual(Math.Sign(crossPercent) * (left - right), 1);
                Assert.LessOrEqual(rollback, 0.05);
                Assert.GreaterOrEqual(minimum, 10);
            }
            finally
            {
                if (tractor != null) Object.DestroyImmediate(tractor.gameObject);
                if (trailer != null) Object.DestroyImmediate(trailer.gameObject);
                Object.DestroyImmediate(world);
                Physics.simulationMode = previous;
            }
        }

        static void AddLoads(WheelState[] wheels, ref double left, ref double right)
        {
            foreach (var wheel in wheels)
                if (wheel.Side < 0) left += wheel.Fz / 1000;
                else right += wheel.Fz / 1000;
        }
    }
}
