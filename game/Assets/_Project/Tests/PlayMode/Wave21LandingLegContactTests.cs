using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic driveway profile, folded heights, approach speed and rest tolerances.
    public class Wave21LandingLegContactTests
    {
        const float Dt = .01f, Crest = 15f, Rise = .14f, Run = 2f;
        static readonly Vector3 Origin = new Vector3(0, -500, 0);

        static double Energy(Rigidbody body)
        {
            Vector3 w = Quaternion.Inverse(body.rotation * body.inertiaTensorRotation) * body.angularVelocity;
            return .5 * (body.mass * body.linearVelocity.sqrMagnitude +
                         Vector3.Dot(w, Vector3.Scale(body.inertiaTensor, w)));
        }

        static Mesh Driveway(GameObject world)
        {
            var floor = new GameObject("Flat");
            floor.transform.SetParent(world.transform, false);
            var box = floor.AddComponent<BoxCollider>();
            box.center = Vector3.down * .5f;
            box.size = new Vector3(100, 1, 300);
            floor.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;
            var ramp = new GameObject("Crest");
            ramp.transform.SetParent(world.transform, false);
            ramp.layer = LayerMask.NameToLayer("WorldKerb");
            ramp.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;
            var vertices = new Vector3[6];
            for (int i = 0; i < 6; i++)
                vertices[i] = new Vector3(i % 2 == 0 ? -4 : 4, i / 2 == 1 ? Rise : 0, Crest + (i / 2 - 1) * Run);
            var mesh = new Mesh { vertices = vertices, triangles = new[] { 0,2,1, 1,2,3, 2,4,3, 3,4,5 } };
            mesh.RecalculateNormals();
            ramp.AddComponent<MeshCollider>().sharedMesh = mesh;
            return mesh;
        }

        [TestCase(.09, true)]
        [TestCase(.45, false)]
        public void FoldedFeetCrossCrestAndSettle(double height, bool touches)
        {
            var mode = Physics.simulationMode;
            var world = new GameObject("B536");
            world.transform.position = Origin;
            VehicleBody tractor = null;
            TrailerBody trailer = null;
            Mesh mesh = null;
            LandingGearDefinition gear = null;
            double saved = 0;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                mesh = Driveway(world);
                Physics.SyncTransforms();
                var data = VehicleDataAsset.LoadDefault();
                var mats = GrayboxMaterials.CreateRuntime();
                tractor = GrayboxTractorBuilder.Build(data, null, mats);
                trailer = GrayboxTrailerBuilder.Build(data, null, mats);
                tractor.ResetPose(Origin, Quaternion.identity);
                trailer.Initialize(tractor.Data, CargoPreset.Gross40t, tractor.Model.MassProps.Mass);
                tractor.ConnectTrailer(trailer, true);
                CombinationPlacement.Tractor(tractor.Model, Origin, Quaternion.identity, out var vp, out var vq);
                tractor.SetPose(vp, vq);
                CombinationPlacement.Coupled(tractor.Model, vp, vq, trailer.Model, 0f, out var tp, out var tq);
                trailer.SetPose(tp, tq);
                gear = trailer.Model.Def.landingGear;
                saved = gear.raisedFootY;
                gear.raisedFootY = height;
                trailer.Model.SetLandingGear(false);
                tractor.Model.InitParking(false);
                tractor.Input = new DriverInput { Selector = GearSelector.Drive };
                tractor.SetMoving(6, 0);
                Physics.SyncTransforms();

                double peak = 0, closest = double.MaxValue;
                string summit = null, peakSample = null;
                int parked = 0;
                double EnergyJ() => Energy(tractor.Body) + Energy(trailer.Body);
                for (int step = 0; step < 1500; step++)
                {
                    var state = trailer.State;
                    var foot = state.LocalToWorld(new Vec3(-gear.halfTrack, height, gear.positionZ));
                    double distance = System.Math.Abs(foot.z - Crest);
                    double gap = foot.y - Origin.y - Rise * System.Math.Max(0, 1 - distance / Run);
                    if (foot.z > Crest + 12)
                    {
                        tractor.Input = new DriverInput { Selector = GearSelector.Neutral, Brake = 1, ParkingBrake = true };
                        parked++;
                    }
                    tractor.Tick(Dt);
                    var legs = tractor.Combination.LandingLegs;
                    string Sample() => System.FormattableString.Invariant(
                        $"B536 WORKING_VALUE h={height} z={foot.z:F3} gap_m={gap:F5} N={legs.NormalLoad:F2} F_N={legs.Force.Magnitude:F2} M_Nm={legs.Torque.Magnitude:F2} E_J={EnergyJ():F6}");
                    if (step == 0 || parked == 1) Debug.Log(Sample());
                    if (distance < closest && distance < .1) { closest = distance; summit = Sample(); }
                    if (legs.NormalLoad > peak)
                    {
                        peak = legs.NormalLoad;
                        peakSample = Sample();
                        Assert.That(legs.Force.Magnitude, Is.GreaterThan(0));
                        Assert.That(legs.Torque.Magnitude, Is.GreaterThan(0));
                    }
                    if (!touches || foot.z > Crest + Run || foot.z < Crest - Run)
                        Assert.That(legs.NormalLoad, Is.Zero);
                    Physics.Simulate(Dt);
                    if (parked == 600) break;
                }
                if (touches) Debug.Log($"B536 peak {peakSample}");
                Debug.Log($"B536 summit {summit} peak_N={peak}");
                Assert.That(parked, Is.EqualTo(600));
                Assert.That(closest, Is.LessThan(.1));
                Assert.That(peak > 0, Is.EqualTo(touches));
                for (int repeat = 0; repeat < 2; repeat++)
                {
                    double start = EnergyJ();
                    for (int i = 0; i < 200; i++)
                    {
                        tractor.Tick(Dt);
                        Assert.That(tractor.Combination.LandingLegs.NormalLoad, Is.Zero);
                        Physics.Simulate(Dt);
                    }
                    Debug.Log($"B536 rest h={height} J={start:F6} -> {EnergyJ():F6}");
                    Assert.That(EnergyJ(), Is.LessThanOrEqualTo(start + .1));
                    Assert.That(EnergyJ(), Is.LessThan(1));
                }
            }
            finally
            {
                if (gear != null) gear.raisedFootY = saved;
                Physics.simulationMode = mode;
                if (tractor) Object.DestroyImmediate(tractor.gameObject);
                if (trailer) Object.DestroyImmediate(trailer.gameObject);
                Object.DestroyImmediate(world);
                if (mesh) Object.DestroyImmediate(mesh);
            }
        }
    }
}
