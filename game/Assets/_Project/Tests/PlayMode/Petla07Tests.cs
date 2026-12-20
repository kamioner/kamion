using System;
using System.IO;
using Game.Core;
using Game.Gameplay;
using Game.Vehicle.Runtime;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class Petla07Tests
    {
        // WORKING_VALUE: synthetic checkpoint and price, no dependency on survey acceptance.
        [TestCase(false)]
        [TestCase(true)]
        public void RebindManifestAfterRestart(bool paid)
        {
            string root = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
            var yard = new GameObject("Petla07");
            try
            {
                var company = new CompanyProfile.Store(root, EconomySettings.Load(Path.Combine(root, "economy.json"))).Create("Test");
                var id = company.Ledger.Accept("job", 0m);
                var flow = new DeliveryFlow(id, "job");
                flow.TryApply(id, 0, DeliveryFlow.Event.Coupled);
                flow.TryApply(id, 1, DeliveryFlow.Event.DockReached);
                var data = VehicleDataAsset.LoadDefault();
                var point = new DriveCheckpoint
                {
                    version = DriveCheckpoint.CurrentVersion, regionId = "r", roadId = "job",
                    tripId = id.ToString("N"), nextRegionId = "",
                    trailer = new DriveCheckpoint.Member { north = -8 }
                };
                var terms = new DeliveryRecovery.Binding
                {
                    profile = company.Id.ToString("N"), tractor = data.name, trailer = data.name,
                    definition = "job", preset = "Cargo24t", grosz = 123
                };
                Assert.AreEqual(SaveVersionGate.Result.Allowed, company.Recovery.AutoSave(point, flow, terms));
                if (paid) company.Ledger.ConfirmUnload(id, 1.23m);

                var store = new CompanyProfile.Store(root, EconomySettings.Load(Path.Combine(root, "economy.json")));
                var reopened = store.Active;
                Assert.AreEqual(SaveVersionGate.Result.Allowed,
                    reopened.Recovery.Inspect(reopened.Id, out var saved, out var restored, out var binding));
                var truckObject = new GameObject("tractor");
                truckObject.transform.SetParent(yard.transform);
                var truck = truckObject.AddComponent<VehicleBody>();
                truck.Initialize(data);
                var box = new GameObject("trailer");
                box.transform.SetParent(yard.transform);
                var trailer = box.AddComponent<TrailerBody>();
                trailer.Initialize(data, paid ? CargoPreset.Cargo24t : CargoPreset.Empty, truck.Model.MassProps.Mass);
                truck.ConnectTrailer(trailer, true);
                var follower = yard.AddComponent<NavStreamFollower>();
                var gate = yard.AddComponent<TrailerPickup>();
                gate.Initialize(truck, follower);
                var manifest = yard.AddComponent<ManifestLoad>();
                manifest.Initialize(truck, gate, follower);
                var streamObject = new GameObject("origin");
                streamObject.transform.SetParent(yard.transform);
                streamObject.SetActive(false);
                var stream = streamObject.AddComponent<WorldStreamer>();
                var type = typeof(NavStreamFollower).Assembly.GetType("Game.Gameplay.DeliveryResumeAdapter", true);
                var adapter = Activator.CreateInstance(type, store, truck);
                var offers = (OfferAcceptance)type.GetProperty("Offers").GetValue(adapter);
                typeof(NavStreamFollower).GetProperty(nameof(follower.Offers)).SetValue(follower, offers);
                type.GetMethod("Restore").Invoke(adapter, new object[] { stream, saved, restored, binding });
                gate.Observe(offers);
                Assert.AreEqual(!paid, manifest.TryLoad(offers));
                Assert.AreEqual(paid ? Guid.Empty : id, manifest.LoadedId);
                Assert.AreEqual(paid ? CargoPreset.Empty : CargoPreset.Cargo24t, trailer.Preset);
                Assert.AreEqual(paid ? DeliveryFlow.Stage.Unloaded : DeliveryFlow.Stage.AtDock, offers.Active.Current);
                Assert.AreEqual(id, offers.Active.DeliveryId);
                Assert.AreSame(reopened, offers.Profile);
                Assert.AreEqual(1, reopened.Ledger.Read().Deliveries.Count);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(yard);
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
