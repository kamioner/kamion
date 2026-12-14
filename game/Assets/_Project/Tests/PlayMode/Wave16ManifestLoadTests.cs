using System;
using System.IO;
using Game.Gameplay;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Wave16ManifestLoadTests
    {
        SimulationMode previous;
        GameObject yard;
        VehicleBody truck;
        TrailerBody trailer;
        TrailerPickup gate;
        ManifestLoad adapter;
        OfferAcceptance offers;
        string path;
        double Mass => truck.Model.MassProps.Mass + trailer.Model.MassProps.Mass;

        T Spawn<T>() where T : Component
        {
            var obj = new GameObject(typeof(T).Name);
            obj.transform.SetParent(yard.transform);
            return obj.AddComponent<T>();
        }

        [SetUp]
        public void Setup()
        {
            // WORKING_VALUE synthetic level yard, offer, timing and motion probes.
            previous = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            yard = new GameObject("B318");
            var slab = Spawn<BoxCollider>();
            var origin = Vector3.down * 500;
            slab.transform.position = origin + Vector3.down * 0.5f;
            slab.size = new Vector3(100, 1, 100);
            slab.gameObject.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;
            truck = Spawn<VehicleBody>();
            truck.Initialize(VehicleDataAsset.LoadDefault());
            trailer = Spawn<TrailerBody>();
            trailer.Initialize(truck.Data, CargoPreset.Empty, truck.Model.MassProps.Mass);
            truck.ConnectTrailer(trailer, true);
            CombinationPlacement.Tractor(truck.Model, origin, Quaternion.identity, out var p, out var q);
            truck.SetPose(p, q);
            CombinationPlacement.Coupled(truck.Model, p, q, trailer.Model, 0, out var tp, out var tq);
            trailer.SetPose(tp, tq);
            Physics.SyncTransforms();
            truck.Model.InitParking(true);
            truck.Input = new DriverInput { ParkingBrake = true };
            path = Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".bin");
            offers = new OfferAcceptance(new DeliveryLedger(path), 0m);
            var follower = yard.AddComponent<NavStreamFollower>();
            typeof(NavStreamFollower).GetProperty(nameof(NavStreamFollower.Offers)).SetValue(follower, offers);
            gate = yard.AddComponent<TrailerPickup>();
            gate.Initialize(truck, follower);
            adapter = yard.AddComponent<ManifestLoad>();
            adapter.Initialize(truck, gate, follower);
        }

        [TearDown]
        public void Cleanup()
        {
            Physics.simulationMode = previous;
            UnityEngine.Object.DestroyImmediate(yard);
            if (path != null) File.Delete(path);
        }

        Guid Confirm(string preset)
        {
            string key = trailer.GetEntityId().ToString();
            offers.Begin(key);
            Assert.IsTrue(offers.TryConfirm("yard", key, preset));
            Assert.IsFalse(adapter.TryLoad(offers));
            gate.Observe(offers);
            Assert.IsTrue(gate.Ready);
            return offers.Active.DeliveryId;
        }

        void Measure(string stage)
        {
            double sum = 0;
            for (int i = 0; i < 1000; i++)
            {
                truck.Tick(0.01f);
                Physics.Simulate(0.01f);
                if (i < 800) continue;
                foreach (var wheel in truck.Model.Wheels) sum += wheel.Fz;
                foreach (var wheel in trailer.Model.Wheels) sum += wheel.Fz;
            }
            Assert.IsTrue(truck.Coupled);
            double weight = Mass * -Physics.gravity.y;
            double reaction = sum / 200;
            TestContext.WriteLine($"{stage} kg={Mass:F2} Fz={reaction:F2} N mg={weight:F2} N");
            // WORKING_VALUE: 1%, ten times tighter than CombinationLabTests' static kingpin check.
            Assert.AreEqual(weight, reaction, weight * 0.01);
        }

        [TestCase(CargoPreset.Cargo24t)]
        [TestCase(CargoPreset.Gross40t)]
        public void Balance(CargoPreset preset)
        {
            double tare = Mass;
            Measure("before");
            var id = Confirm(preset.ToString());
            adapter.SendMessage("FixedUpdate");
            Assert.AreEqual(id, adapter.LoadedId);
            Assert.AreEqual(preset, trailer.Preset);
            Assert.IsFalse(adapter.TryLoad(offers));
            Assert.AreEqual(preset == CargoPreset.Cargo24t ? tare + 24000 : 40000, Mass, 0.01);
            Assert.AreEqual(trailer.Model.MassProps.Mass, trailer.Body.mass, 0.01);
            Measure(preset.ToString());
            Assert.IsFalse(adapter.TryUnload(Guid.NewGuid()));
            Assert.IsTrue(adapter.TryUnload(id));
            Assert.IsFalse(adapter.TryUnload(id));
            Assert.IsFalse(adapter.TryLoad(offers));
            Assert.AreEqual(tare, Mass, 0.01);
            Measure("after");
        }

        [Test]
        public void MovingOrDetached()
        {
            var id = Confirm("Cargo24t");
            truck.Body.linearVelocity = Vector3.left;
            Assert.IsFalse(adapter.TryLoad(offers));
            truck.Body.linearVelocity = Vector3.zero;
            trailer.Body.angularVelocity = Vector3.up;
            Assert.IsFalse(adapter.TryLoad(offers));
            trailer.Body.angularVelocity = Vector3.zero;
            Assert.IsTrue(adapter.TryLoad(offers));
            trailer.Body.linearVelocity = Vector3.back;
            Assert.IsFalse(adapter.TryUnload(id));
            trailer.Body.linearVelocity = Vector3.zero;
            truck.Combination.FifthWheel.Release();
            Assert.IsFalse(adapter.TryUnload(id));
            Assert.AreEqual(id, adapter.LoadedId);
        }

        [TestCase("1")]
        [TestCase("Empty")]
        [TestCase("unknown")]
        public void InvalidPreset(string preset)
        {
            Confirm(preset);
            Assert.IsFalse(adapter.TryLoad(offers));
            Assert.AreEqual(CargoPreset.Empty, trailer.Preset);
        }
    }
}
