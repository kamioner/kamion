using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Wave16TrailerPickupTests
    {
        // WORKING_VALUE: synthetic yard, offer and stationary approach samples.
        GameObject yard;
        VehicleBody truck;
        TrailerBody assigned;
        TrailerPickup pickup;
        OfferAcceptance offers;
        string path;
        readonly List<(Guid, bool)> changes = new();

        T Spawn<T>() where T : Component
        {
            var obj = new GameObject(typeof(T).Name);
            obj.transform.SetParent(yard.transform);
            return obj.AddComponent<T>();
        }

        TrailerBody Trailer()
        {
            var body = Spawn<TrailerBody>();
            body.Initialize(truck.Data, CargoPreset.Empty, truck.Model.MassProps.Mass);
            return body;
        }

        [SetUp]
        public void Setup()
        {
            yard = new GameObject("B317");
            truck = Spawn<VehicleBody>();
            truck.Initialize(VehicleDataAsset.LoadDefault());
            assigned = Trailer();
            path = Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".bin");
            offers = new OfferAcceptance(new DeliveryLedger(path), 0m);
            var follower = yard.AddComponent<NavStreamFollower>();
            typeof(NavStreamFollower).GetProperty(nameof(NavStreamFollower.Offers)).SetValue(follower, offers);
            pickup = yard.AddComponent<TrailerPickup>();
            pickup.Initialize(truck, follower);
            changes.Clear();
            pickup.ReadinessChanged += (id, ready) => changes.Add((id, ready));
        }

        [TearDown]
        public void Cleanup()
        {
            UnityEngine.Object.DestroyImmediate(yard);
            if (path != null) File.Delete(path);
        }

        void Confirm()
        {
            string id = assigned.GetEntityId().ToString();
            offers.Begin(id);
            Assert.IsTrue(offers.TryConfirm("yard", id, CargoPreset.Empty.ToString()));
        }

        void Sample() => pickup.SendMessage("FixedUpdate");

        [Test]
        public void OnlyPhysicalCaptureStartsDrivingAndReleaseRevertsIt()
        {
            Confirm();
            truck.ConnectTrailer(assigned, false);
            CombinationPlacement.Tractor(truck.Model, Vector3.down * 500f, Quaternion.identity, out var p, out var q);
            CombinationPlacement.Coupled(truck.Model, p, q, assigned.Model, 0f, out var tp, out var tq);
            assigned.SetPose(tp, tq);
            var combination = truck.Combination;
            truck.SetPose(p + Vector3.right * (float)(2 * combination.FifthWheel.Def.captureDistance), q);
            combination.CouplingArmed = true;
            truck.Tick(0.01f);
            Sample();
            Assert.IsFalse(truck.Coupled);
            Assert.AreEqual(DeliveryFlow.Stage.AwaitingCoupling, offers.Active.Current);
            truck.SetPose(p, q);
            Sample();
            Assert.IsFalse(pickup.Ready);
            truck.Tick(0.01f);
            Assert.IsTrue(truck.Coupled);
            Sample();
            Sample();
            Assert.AreEqual(DeliveryFlow.Stage.Driving, offers.Active.Current);
            combination.FifthWheel.Release();
            Sample();
            Assert.AreEqual(DeliveryFlow.Stage.AwaitingCoupling, offers.Active.Current);
            var id = offers.Active.DeliveryId;
            CollectionAssert.AreEqual(new[] { (id, true), (id, false) }, changes);
        }

        [Test]
        public void ForeignCoupledTrailerCancelsDockAndOnlyAssignedCanResume()
        {
            truck.ConnectTrailer(assigned, true);
            Sample();
            Assert.IsEmpty(changes);
            Confirm();
            Sample();
            var id = offers.Active.DeliveryId;
            Assert.IsTrue(offers.Active.TryApply(id, pickup.NextSequence(), DeliveryFlow.Event.DockReached));
            truck.ConnectTrailer(Trailer(), true);
            Assert.IsTrue(truck.Coupled);
            Sample();
            Sample();
            Assert.AreEqual(DeliveryFlow.Stage.AwaitingCoupling, offers.Active.Current);
            truck.ConnectTrailer(assigned, true);
            Sample();
            Assert.AreEqual(DeliveryFlow.Stage.Driving, offers.Active.Current);
            CollectionAssert.AreEqual(new[] { (id, true), (id, false), (id, true) }, changes);
        }
    }
}
