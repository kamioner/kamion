using System;
using System.IO;
using Game.Gameplay;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class Petla04Tests
    {
        [TestCase(CargoPreset.Cargo24t)]
        [TestCase(CargoPreset.Gross40t)]
        public void SameManifestAcrossShiftAndRecoupling(CargoPreset preset)
        {
            var yard = new GameObject(nameof(Petla04Tests));
            var path = Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".bin");
            try
            {
                var truck = new GameObject("tractor").AddComponent<VehicleBody>();
                truck.transform.SetParent(yard.transform);
                truck.Initialize(VehicleDataAsset.LoadDefault());
                TrailerBody Spawn(CargoPreset initial)
                {
                    var body = new GameObject("trailer").AddComponent<TrailerBody>();
                    body.transform.SetParent(yard.transform);
                    body.Initialize(truck.Data, initial, truck.Model.MassProps.Mass);
                    return body;
                }

                var trailer = Spawn(CargoPreset.Empty);
                truck.ConnectTrailer(trailer, true);
                var offers = new OfferAcceptance(new DeliveryLedger(path), 0m);
                var nav = yard.AddComponent<NavStreamFollower>();
                typeof(NavStreamFollower).GetProperty(nameof(NavStreamFollower.Offers)).SetValue(nav, offers);
                var gate = yard.AddComponent<TrailerPickup>();
                gate.Initialize(truck, nav);
                var load = yard.AddComponent<ManifestLoad>();
                load.Initialize(truck, gate, nav);
                string key = trailer.GetEntityId().ToString();
                offers.Begin(key);
                Assert.IsTrue(offers.TryConfirm("yard", key, preset.ToString()));
                var id = offers.Active.DeliveryId;
                gate.Observe(offers);
                Assert.IsTrue(load.TryLoad(offers));
                var mass = trailer.Model.MassProps.Mass;
                void Observe(bool ready)
                {
                    gate.Observe(offers);
                    Assert.AreEqual(ready, gate.Ready);
                    Assert.AreEqual(ready ? DeliveryFlow.Stage.Driving : DeliveryFlow.Stage.AwaitingCoupling,
                        offers.Active.Current);
                    Assert.AreEqual(id, offers.Active.DeliveryId);
                    Assert.AreEqual(id, load.LoadedId);
                    Assert.IsFalse(load.TryLoad(offers));
                    Assert.AreEqual(mass, trailer.Model.MassProps.Mass);
                    Assert.AreEqual((float)mass, trailer.Body.mass);
                    if (!ready) Assert.IsFalse(load.TryUnload(id));
                }

                Observe(true);
                // WORKING_VALUE synthetic tile translation without global origin notifications.
                var offset = Vector3.right * 2048f;
                truck.Body.position += offset;
                trailer.Body.position += offset;
                Observe(true);
                Assert.IsTrue(offers.Active.TryApply(id, gate.NextSequence(), DeliveryFlow.Event.DockReached));
                truck.Combination.FifthWheel.Release();
                Observe(false);
                truck.ConnectTrailer(Spawn(preset), true);
                Observe(false);
                truck.ConnectTrailer(trailer, true);
                Observe(true);
                Observe(true);
                trailer.SetCargo(CargoPreset.Empty, truck.Model.MassProps.Mass, truck.Combination);
                Assert.IsFalse(load.TryUnload(id));
                gate.Observe(offers);
                Assert.IsFalse(gate.Ready);
                Assert.AreEqual(DeliveryFlow.Stage.AwaitingCoupling, offers.Active.Current);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(yard);
                File.Delete(path);
            }
        }
    }
}
