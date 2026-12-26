using System;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;
using System.IO;
using Game.Cameras;
using Game.Gameplay;
using Game.UI.Layout;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;

namespace Game.Tests
{
    public class Wave16RampSettlementTests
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
            yard = new GameObject("B319");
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
            path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".bin");

            ledger = new DeliveryLedger(path);
            offers = new OfferAcceptance(ledger, 100m);
            var follower = yard.AddComponent<NavStreamFollower>();
            typeof(NavStreamFollower).GetProperty(nameof(NavStreamFollower.Offers)).SetValue(follower, offers);
            gate = yard.AddComponent<TrailerPickup>();
            gate.Initialize(truck, follower);
            adapter = yard.AddComponent<ManifestLoad>();
            adapter.Initialize(truck, gate, follower);
            dock = new Footprint(tp.x, tp.z, 0, 3, 15);
            tare = Mass;
            id = Confirm("Cargo24t");
            Assert.IsTrue(adapter.TryLoad(offers));
            settlement = new RampSettlement(ledger, follower, truck, "A", "client", 42.75m);
        }

        [TearDown]
        public void Cleanup()
        {
            Physics.simulationMode = previous;
            UnityEngine.Object.DestroyImmediate(yard);
            if (path == null) return;
            File.Delete(path);
            File.Delete(path + ".lock");
            File.Delete(path + ".tmp");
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


        DeliveryLedger ledger;
        RampSettlement settlement;
        Footprint dock;
        double tare;
        Guid id;
        // WORKING_VALUE synthetic box centred at the trailer body origin on this test yard.
        Footprint Box => new Footprint(trailer.Body.position.x, trailer.Body.position.z,
            trailer.Body.rotation.eulerAngles.y * Mathf.Deg2Rad, 2.5, 14);

        void Shift(float metres)
        {
            var delta = Vector3.forward * metres;
            truck.SetPose(truck.Body.position + delta, truck.Body.rotation);
            trailer.SetPose(trailer.Body.position + delta, trailer.Body.rotation);
        }

        void Blocked(UnloadGate.Result reason, string name = "A")
        {
            Assert.AreEqual(reason, settlement.Evaluate(name, dock, Box, 0));
            Assert.IsNull(settlement.Confirm(name, dock, Box, 0, 10));
            Assert.AreEqual(100m, ledger.Read().Balance);
            Assert.AreEqual(id, adapter.LoadedId);
            Assert.AreEqual(DeliveryReceipt.Status.Pending, DeliveryReceipt.Find(ledger.Read(), id).State);
        }

        [Test]
        public void WaitingForConfirmationDoesNotAllocateOrPay()
        {
            var box = Box;
            Assert.IsTrue(settlement.CanConfirm("A", dock, box, 0));
            // Warm the actual delegates before counting. First use of a new delegate
            // body in Mono can allocate even when CanConfirm has already run.
            TestDelegate once = () => { settlement.CanConfirm("A", dock, box, 0); };
            once();
            Assert.That(once, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
            int ready = 0;
            void WaitAtDock()
            {
                ready = 0;
                for (int frame = 0; frame < 256; frame++)
                    if (settlement.CanConfirm("A", dock, box, 0)) ready++;
            }
            GcAllocCounter.AssertZero(WaitAtDock, warmup: WaitAtDock);
            Assert.AreEqual(256, ready);
            Assert.AreEqual(DeliveryReceipt.Status.Pending, DeliveryReceipt.Find(ledger.Read(), id).State);
        }

        [Test]
        public void RecorderReadsRearContactsAndIgnoresOwnBodiesWithoutGarbage()
        {
            Spawn<WorldStreamer>();
            var recorder = new DockTrailRecorder();
            var fence = Spawn<BoxCollider>();
            fence.transform.position = new Vector3(3, -499.5f, (float)dock.Z);
            fence.size = new Vector3(1, 1, 8);
            Physics.SyncTransforms();
            double rear = 0;
            foreach (var wheel in trailer.Model.Wheels) rear = Math.Min(rear, wheel.Axle.positionZ);
            void At(double z)
            {
                foreach (var wheel in trailer.Model.Wheels)
                {
                    wheel.Contact = true;
                    wheel.ContactPoint = new Vec3(wheel.Side, -500, z + (wheel.Axle.positionZ == rear ? 0 : 1));
                }
                recorder.Observe(truck, dock);
            }
            At(dock.Z + 1);
            Assert.That(() => At(dock.Z), UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
            Assert.AreEqual(2, recorder.Trail.Count);
            var last = recorder.Trail[1];
            Assert.AreEqual(dock.Z, last.Wheels.Right.Z, .001);
            Assert.AreEqual(1, last.Side);
            Assert.AreEqual(1.5, last.Gap, .001);
        }

        [TestCase(0.01, 16f / 9)]
        [TestCase(4, 4f / 3)]
        [TestCase(7, 21f / 9)]
        public void InterruptEitherShotWithPaymentAlreadyOnDisk(double at, float aspect)
        {
            var stream = Spawn<WorldStreamer>();
            var owner = yard.AddComponent<CourseFinale>();
            var camera = Spawn<Camera>();
            camera.aspect = aspect;
            camera.fieldOfView = 68;
            var rig = camera.gameObject.AddComponent<CameraRig>();
            rig.cam = camera;
            rig.SetMode(CameraMode.Orbit);
            var before = camera.transform.position;
            float scale = Time.timeScale;
            var root = new UnityEngine.UIElements.VisualElement();
            var trail = new DockTrail();
            for (int i = 50; i >= 0; i--)
                trail.Record(new DockTrail.Axle(new DockTrail.Point(-1, -500, dock.Z + i),
                    new DockTrail.Point(1, -500, dock.Z + i)));
            Assert.IsTrue(settlement.Confirm("A", dock, Box, 0, 20).HasValue);
            using (var replay = new DockReplay(owner, camera, truck, trail, dock, stream))
            {
                replay.Start(root);
                Assert.IsTrue(replay.Continue(at, false));
                Assert.AreEqual(0, Time.timeScale);
                Assert.IsTrue(UiFocus.IsTop(owner));
                Assert.IsFalse(rig.enabled);
                if (at >= DockSequence.RampSeconds)
                {
                    Assert.Greater(Vector3.Dot(camera.transform.forward, Vector3.down), .999f);
                    for (int i = 0; i < trail.Count; i++)
                    {
                        var p = trail[i].Wheels.Right;
                        var uv = camera.WorldToViewportPoint(new Vector3((float)p.X, (float)p.Y, (float)p.Z));
                        Assert.That(uv.x, Is.InRange(.05f, .95f));
                        Assert.That(uv.y, Is.InRange(.12f, .88f));
                    }
                }
                Assert.AreEqual(142.75m, new DeliveryLedger(path).Read().Balance);
                Assert.IsFalse(replay.Continue(at, true));
            }
            Assert.AreEqual(0, root.childCount);
            Assert.IsFalse(UiFocus.IsTop(owner));
            Assert.AreEqual(scale, Time.timeScale);
            Assert.IsTrue(rig.enabled);
            Assert.AreEqual(CameraMode.Orbit, rig.mode);
            Assert.AreEqual(before, camera.transform.position);
            Assert.AreEqual(Quaternion.identity, camera.transform.rotation);
            Assert.AreEqual(68, camera.fieldOfView);
            Assert.AreEqual(DeliveryLedger.Result.AlreadyPaid, new DeliveryLedger(path).ConfirmUnload(id, 42.75m));
            Assert.AreEqual(142.75m, ledger.Read().Balance);
        }

        [Test]
        public void PassThroughThenParkAndConfirmTwice()
        {
            Shift(-10);
            Blocked(UnloadGate.Result.OutsideEnvelope);
            Shift(10);
            truck.Body.linearVelocity = trailer.Body.linearVelocity = Vector3.forward;
            Blocked(UnloadGate.Result.Moving);
            Shift(10);
            Blocked(UnloadGate.Result.OutsideEnvelope);
            Shift(-10);
            var receipt = settlement.Confirm("A", dock, Box, 0, 20).Value;
            Assert.AreEqual(id, receipt.DeliveryId);
            Assert.AreEqual("client", receipt.ClientId);
            Assert.AreEqual(20d, receipt.SimulationSeconds);
            Assert.AreEqual(42.75m, receipt.Entry.Payment);
            Assert.IsNull(settlement.Confirm("A", dock, Box, 0, 21));
            Assert.AreEqual(142.75m, ledger.Read().Balance);
            Assert.AreEqual(1, ledger.Read().Deliveries.Count);
            Assert.AreEqual(DeliveryFlow.Stage.Unloaded, offers.Active.Current);
            Assert.AreEqual(Guid.Empty, adapter.LoadedId);
            Assert.AreEqual(CargoPreset.Empty, trailer.Preset);
            Assert.AreEqual(tare, Mass, 0.01);
            Assert.IsFalse(adapter.TryLoad(offers));
        }

        [Test]
        public void GateRechecksBothBodiesBrakeAndCoupling()
        {
            Blocked(UnloadGate.Result.WrongDock, "B");
            trailer.Body.angularVelocity = Vector3.up;
            Blocked(UnloadGate.Result.Moving);
            trailer.Body.angularVelocity = Vector3.zero;
            truck.Input.ParkingBrake = false;
            Blocked(UnloadGate.Result.ParkingBrakeReleased);
            truck.Input.ParkingBrake = true;
            truck.Combination.FifthWheel.Release();
            Assert.IsNull(settlement.Confirm("A", dock, Box, 0, 12));
            Assert.AreEqual(100m, ledger.Read().Balance);
            Assert.AreEqual(id, adapter.LoadedId);
        }

        [Test]
        public void MovingAfterPaymentDefersReleaseWithoutSecondPayment()
        {
            Assert.IsNull(settlement.Confirm("A", dock, Box, 0, 30, _ => trailer.Body.angularVelocity = Vector3.up));
            Assert.AreEqual(id, adapter.LoadedId);
            Assert.AreEqual(142.75m, ledger.Read().Balance);
            trailer.Body.angularVelocity = Vector3.zero;
            var receipt = settlement.Confirm("A", dock, Box, 0, 40, _ => Assert.Fail()).Value;
            Assert.AreEqual(42.75m, receipt.Entry.Payment);
            Assert.AreEqual(Guid.Empty, adapter.LoadedId);
            Assert.AreEqual(142.75m, ledger.Read().Balance);
        }

        [Test]
        public void InterruptedAfterDurablePaymentBeforeRelease()
        {
            Assert.Throws<IOException>(() => settlement.Confirm("A", dock, Box, 0, 30, receipt =>
            {
                Assert.AreEqual(id, receipt.DeliveryId);
                Assert.AreEqual(142.75m, new DeliveryLedger(path).Read().Balance);
                Assert.AreEqual(id, adapter.LoadedId);
                Assert.AreEqual(DeliveryFlow.Stage.AtDock, offers.Active.Current);
                throw new IOException("WORKING_VALUE interruption");
            }));
            Assert.AreEqual(CargoPreset.Cargo24t, trailer.Preset);
            var retry = settlement.Confirm("A", dock, Box, 0, 40, _ => Assert.Fail()).Value;
            Assert.AreEqual(30d, retry.SimulationSeconds);
            Assert.AreEqual(142.75m, ledger.Read().Balance);
            Assert.AreEqual(Guid.Empty, adapter.LoadedId);
        }
    }
}
