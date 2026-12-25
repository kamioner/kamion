using Game.Core.Navigation;
using Game.UI.Navigation;
using Game.UI.Skins;
using UnityEngine.UIElements;
using System;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;
using System.IO;
using Game.Gameplay;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Petla08Tests
    {
        SimulationMode previous;
        GameObject yard;
        VehicleBody truck;
        TrailerBody trailer;
        TrailerPickup gate;
        ManifestLoad adapter;
        OfferAcceptance offers;
        string path;
        const decimal Opening = 320m, Agreed = 100m;
        DeliveryLedger ledger;
        NavStreamFollower follower;
        Footprint dock;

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
            yard = new GameObject("Petla08");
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

            ledger = new DeliveryLedger(path);
            offers = new OfferAcceptance(ledger, Opening);
            follower = yard.AddComponent<NavStreamFollower>();
            typeof(NavStreamFollower).GetProperty(nameof(NavStreamFollower.Offers)).SetValue(follower, offers);
            gate = yard.AddComponent<TrailerPickup>();
            gate.Initialize(truck, follower);
            adapter = yard.AddComponent<ManifestLoad>();
            adapter.Initialize(truck, gate, follower);
            dock = new Footprint(tp.x, tp.z, 0, 3, 15);
        }

        // WORKING_VALUE: synthetic straight road and pickup, independent of the job catalog.
        static RouteGraph Road()
        {
            var nodes = new[] { Vector2.zero, Vector2.right * 1000, Vector2.right * 2000 };
            var graph = new RouteGraph
            {
                NodePos = nodes, NodeFlags = new byte[3],
                EdgeFrom = new[] { 0, 1 }, EdgeTo = new[] { 1, 2 },
                EdgeLength = new[] { 1000f, 1000f }, EdgeClass = new byte[2],
                EdgeFlags = new byte[2], EdgeName = new ushort[2],
                EdgeMaxSpeed = new byte[] { 40, 40 }, EdgeMaxSpeedOsm = new[] { true, true },
                EdgeStart = new[] { 0, 2, 4 }, Names = new[] { "" },
                Points = new[] { nodes[0], nodes[1], nodes[1], nodes[2] }
            };
            graph.BuildAdjacency();
            return graph;
        }

        [TearDown]
        public void Cleanup()
        {
            Physics.simulationMode = previous;
            UnityEngine.Object.DestroyImmediate(yard);
            if (path == null) return;
            foreach (string suffix in new[] { "", ".bak", ".tmp", ".lock" })
                File.Delete(path + suffix);
        }

        static void Submit(Button button)
        {
            Assert.IsTrue(button.enabledInHierarchy);
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

        Footprint Box => new Footprint(trailer.Body.position.x, trailer.Body.position.z,
            trailer.Body.rotation.eulerAngles.y * Mathf.Deg2Rad, 2.5, 14);

        void Shift(float metres)
        {
            var delta = Vector3.forward * metres;
            truck.SetPose(truck.Body.position + delta, truck.Body.rotation);
            trailer.SetPose(trailer.Body.position + delta, trailer.Body.rotation);
            Physics.SyncTransforms();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PaidDeliveryDoesNotBlockTheReturnOffer(bool followDelivery)
        {
            const string region = "dw678-06", outbound = "etap2-tam", back = "etap2-powrot";
            var nav = NavigationService.Install(yard, truck.transform, null, yard.transform, region);
            follower.nav = nav;
            var key = trailer.GetEntityId().ToString();
            offers.Begin(key);
            Assert.IsTrue(offers.TryConfirm(outbound, key, "Cargo24t"));
            gate.Observe(offers);
            Assert.IsTrue(adapter.TryLoad(offers));
            // WORKING_VALUE: last leg only, with an optional unrelated GPS destination.
            var data = new NavTripData { id = followDelivery ? outbound : "tour", label = "GPS",
                tiles = new[] { region }, goalTile = region, goalX = 1975 };
            var trip = new NavTrip(data, _ => (true, 0d, 0d), strict: followDelivery);
            nav.StartTrip(trip, 0, 0, remember: false);
            var ramp = new RampSettlement(ledger, follower, truck, "A", "client", 251m);
            Assert.IsTrue(ramp.Confirm("A", dock, Box, 0, 211).HasValue);
            Assert.AreEqual(Opening + 251m, ledger.Read().Balance);
            Assert.AreEqual(DeliveryFlow.Stage.Unloaded, offers.Active.Current);
            var board = new DispatchModel();
            var ids = new[] { "tour", back };
            board.Sync(ids, ids, nav.Trip?.Id, null, _ => { });
            board.Select(back);
            Assert.IsTrue(board.CanConfirm, board.Status);
            if (followDelivery) Assert.IsNull(nav.Trip);
            else Assert.AreSame(trip, nav.Trip);
        }

        [Test]
        public void DispatchToGpsToRampAndDurableReceipt()
        {
            const string region = "bialystok-kleeberga";
            var nav = NavigationService.Install(yard, truck.transform, null, yard.transform, region);
            var road = Road();
            nav.SetGraphForTest(road);
            Deliver(0, nav, road);
            Deliver(1, nav, road);
        }

        void Deliver(int run, NavigationService nav, RouteGraph road)
        {
            const string region = "bialystok-kleeberga";
            nav.SetPoseForTest(Vector2.right * 25, 90, 0);
            var job = new NavTripData { id = "out", label = "Dostawa", tiles = new[] { region },
                goalTile = region, goalX = 1975, cargoPreset = "Cargo24t" };

            // Isolate the missing surveyed catalog and streamer. The board owns selection and confirmation.
            offers.Begin(trailer.GetEntityId().ToString());
            nav.RequestTrip = selected =>
            {
                Assert.AreEqual(job.id, selected);
                Assert.IsTrue(offers.TryConfirm(selected, trailer.GetEntityId().ToString(), job.cargoPreset));
                var trip = new NavTrip(job, _ => (true, 0d, 0d), strict: true);
                trip.Legs[0].Graph = road;
                nav.StartTrip(trip, 0, 0, remember: false);
            };
            var model = new DispatchModel();
            model.Sync(new[] { job.id }, new[] { job.label }, null, null, nav.RequestTrip);
            using (var board = new DispatchBoard(model, () => { }))
            {
                var root = GameObject.Find("Dispatch").GetComponent<UIDocument>().rootVisualElement;
                Submit(root.Q<Button>("offers"));
                Submit(root.Q<ScrollView>("choices").contentContainer.Q<Button>());
                if (run == 0) Assert.IsNull(offers.Active); else Assert.AreEqual(DeliveryFlow.Stage.Unloaded, offers.Active.Current);
                Submit(root.Q<Button>("confirm"));
            }

            var id = offers.Active.DeliveryId;
            Assert.AreNotEqual(Guid.Empty, id);
            gate.Observe(offers);
            Assert.IsTrue(adapter.TryLoad(offers));
            Assert.AreEqual(id, adapter.LoadedId);
            Assert.AreEqual(DeliveryFlow.Stage.Driving, offers.Active.Current);
            nav.StepTripForTest();
            Assert.AreEqual(offers.Active.DefinitionId, nav.Trip.Id);
            Assert.IsTrue(nav.Path.HasRoute);
            for (int x = 25; x <= 1975; x += 10)
                nav.StepForTest(Vector2.right * x, 90, x == 1975 ? 0 : 10, 1);
            Assert.IsTrue(nav.Guidance.Arrived);

            var ramp = new RampSettlement(ledger, follower, truck, "A", "client", Agreed);
            Shift(10);
            Assert.IsNull(ramp.Confirm("A", dock, Box, 0, 200));
            Shift(-10);
            truck.Input.ParkingBrake = false;
            Assert.IsNull(ramp.Confirm("A", dock, Box, 0, 210));
            Assert.AreEqual(Opening + run * Agreed, new DeliveryLedger(path).Read().Balance);
            truck.Input.ParkingBrake = true;
            Assert.AreEqual(id, ramp.Confirm("A", dock, Box, 0, 211).Value.DeliveryId);
            Assert.IsNull(ramp.Confirm("A", dock, Box, 0, 212));
            Assert.AreEqual(DeliveryFlow.Stage.Unloaded, offers.Active.Current);
            Assert.AreEqual(Guid.Empty, adapter.LoadedId);

            var saved = new DeliveryLedger(path).Read();
            var receipt = DeliveryReceipt.Find(saved, id);
            Assert.AreEqual(run + 1, saved.Deliveries.Count);
            Assert.AreEqual(DeliveryReceipt.Status.Paid, receipt.State);
            Assert.AreEqual(Agreed, receipt.Payment);
            Assert.AreEqual((run + 1) * Agreed, saved.Balance - Opening);
            TestContext.WriteLine($"{id} PLN {receipt.Payment} saldo {Opening} -> {saved.Balance}");
        }
    }
}
