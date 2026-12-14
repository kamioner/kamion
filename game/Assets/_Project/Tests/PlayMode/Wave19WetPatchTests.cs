using System.Linq;
using Game.Controls;
using Game.Core;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Wave19WetPatchTests
    {
        // WORKING_VALUE: geometry, speed, timing and tolerances of the synthetic track.
        const float Dt = 0.01f;
        static readonly Vector3 Origin = new(0, -500, 0);

        static BoxCollider Asphalt(Transform parent, Vector3 center, Vector3 size)
        {
            var obj = new GameObject("Asphalt");
            obj.transform.SetParent(parent);
            obj.transform.position = center;
            obj.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;
            var box = obj.AddComponent<BoxCollider>();
            box.size = size;
            return box;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnlyLastRightTrailerWheelCrossesPatch(bool wet)
        {
            float weather = RoadWetness.Value;
            Assert.AreEqual(0f, weather, "Dry control requires dry ambient weather");
            var mode = Physics.simulationMode;
            var track = new GameObject("B433");
            VehicleBody tractor = null;
            TrailerBody trailer = null;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                Asphalt(track.transform, Origin + Vector3.down * .5f, new Vector3(20, 1, 100));
                var data = VehicleDataAsset.LoadDefault();
                var mats = GrayboxMaterials.CreateRuntime();
                tractor = GrayboxTractorBuilder.Build(data, null, mats);
                trailer = GrayboxTrailerBuilder.Build(data, null, mats);
                tractor.ResetPose(Origin, Quaternion.identity);
                trailer.Initialize(data, CargoPreset.Cargo24t, tractor.Model.MassProps.Mass);
                tractor.ConnectTrailer(trailer, true);
                CombinationPlacement.Tractor(tractor.Model, Origin, Quaternion.identity, out var p, out var q);
                tractor.SetPose(p, q);
                CombinationPlacement.Coupled(tractor.Model, p, q, trailer.Model, 0, out var tp, out var tq);
                trailer.SetPose(tp, tq);
                tractor.Model.InitParking(false);
                tractor.SetMoving(10, 11);
                tractor.Input = new DriverInput { Selector = GearSelector.Drive };
                Physics.SyncTransforms();
                void Step()
                {
                    tractor.Tick(Dt);
                    Physics.Simulate(Dt);
                }
                for (int i = 0; i < 50; i++) Step();

                var target = trailer.Model.Wheels.Where(w => w.Side > 0).OrderBy(w => w.ContactPoint.z).First();
                var wheels = tractor.Model.Wheels.Concat(trailer.Model.Wheels).ToArray();
                // Slightly raised insert avoids coplanar raycast ties. Ahead of the last axle only.
                var patch = Asphalt(track.transform,
                    new Vector3((float)target.ContactPoint.x, Origin.y - .049f, (float)target.ContactPoint.z + .75f),
                    new Vector3(.6f, .1f, .7f));
                Physics.SyncTransforms();
                var rain = new RainTransition(.03, .04);
                if (wet) tractor.Ground.SetLocalRain(patch, rain);
                double dry = SurfaceTable.Get(SurfaceKind.DryAsphalt).Friction;
                double soaked = SurfaceTable.Get(SurfaceKind.WetAsphalt).Friction;
                bool inside = false;
                int changes = 0;
                for (int tick = 0; tick < 25; tick++)
                {
                    rain.Advance(true, Dt);
                    Step();
                    bool onPatch = System.Math.Abs(target.ContactPoint.z - patch.transform.position.z) < .35;
                    bool edge = onPatch != inside;
                    if (edge) changes++;
                    inside = onPatch;
                    foreach (var w in wheels)
                    {
                        Assert.IsTrue(w.Contact, w.Name);
                        if (edge || tick == 0 || tick == 24)
                            Debug.Log($"B433 wet={wet} tick={tick} inside={inside} wheel={w.Name} target={w == target} mu={w.FrictionScale}");
                        Assert.AreEqual(wet && inside && w == target ? soaked : dry, w.FrictionScale, 1e-6, w.Name);
                    }
                    Assert.AreEqual(weather, RoadWetness.Value);
                }
                Assert.AreEqual(2, changes);
                Assert.IsFalse(inside);
            }
            finally
            {
                if (tractor != null) Object.DestroyImmediate(tractor.gameObject);
                if (trailer != null) Object.DestroyImmediate(trailer.gameObject);
                Object.DestroyImmediate(track);
                Physics.simulationMode = mode;
            }
        }

        [Test]
        public void CachedPatchTracksWettingPauseDryingAndRemoval()
        {
            var track = new GameObject("B433 cache");
            try
            {
                var patch = Asphalt(track.transform, Origin, Vector3.one);
                Physics.SyncTransforms();
                var query = new UnityGroundQuery(UnityGroundQuery.ResolveVehicleLayer());
                var rain = new RainTransition(2, 4);
                double dry = SurfaceTable.Get(SurfaceKind.DryAsphalt).Friction;
                double wet = SurfaceTable.Get(SurfaceKind.WetAsphalt).Friction;
                double Sample()
                {
                    Assert.IsTrue(query.Raycast(new Vec3(0, -499, 0), new Vec3(0, -1, 0), 2, out var hit));
                    Debug.Log($"B433 cache mu={hit.FrictionScale}");
                    return hit.FrictionScale;
                }
                double baseline = Sample();
                query.SetLocalRain(patch, rain);
                rain.Advance(true, 1);
                Assert.AreEqual((dry + wet) / 2, Sample(), 1e-6);
                rain.Advance(false, 0);
                Assert.AreEqual((dry + wet) / 2, Sample(), 1e-6);
                rain.Advance(false, 4);
                Assert.AreEqual(dry, Sample());
                rain.Advance(true, 2);
                Assert.AreEqual(wet, Sample(), 1e-6);
                query.SetLocalRain(patch, null);
                Assert.AreEqual(baseline, Sample());
            }
            finally { Object.DestroyImmediate(track); }
        }
    }
}
