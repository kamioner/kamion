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
        // WORKING_VALUE synthetic terms. Reopen after marker, ledger, checkpoint and payment.
        [TestCase(false, 0), TestCase(false, 1), TestCase(false, 2), TestCase(false, 3)]
        [TestCase(true, 0), TestCase(true, 1), TestCase(true, 2), TestCase(true, 3)]
        public void DispatchRestart(bool existing, int cut)
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                var settings = EconomySettings.Load(Path.Combine(root, "economy.json"));
                var company = new CompanyProfile.Store(root, settings).Create("Test");
                Guid Write(int step)
                {
                    if (step == 0) return Guid.Empty;
                    var id = company.Ledger.Accept("job", 0m);
                    if (step == 1) return id;
                    var point = new DriveCheckpoint
                    {
                        version = DriveCheckpoint.CurrentVersion, regionId = "r", roadId = "job",
                        tripId = id.ToString("N"), nextRegionId = "",
                        trailer = new DriveCheckpoint.Member { north = -8 }
                    };
                    var terms = new DeliveryRecovery.Binding
                    {
                        profile = company.Id.ToString("N"), tractor = "a", trailer = "b",
                        definition = "job", preset = "Cargo24t", grosz = 123
                    };
                    Assert.AreEqual(SaveVersionGate.Result.Allowed,
                        company.Recovery.AutoSave(point, new DeliveryFlow(id, "job"), terms));
                    if (step == 3) company.Ledger.ConfirmUnload(id, 1.23m);
                    return id;
                }
                var previous = Write(existing ? 3 : 0);
                File.WriteAllText(Path.Combine(company.DirectoryPath, "dispatch.active"), "");
                var current = Write(cut);
                for (int repeat = 0; repeat < 2; repeat++)
                {
                    company = new CompanyProfile.Store(root, settings).Active;
                    var result = company.Recovery.Inspect(company.Id, out _, out var flow, out var terms);
                    Assert.AreEqual(!existing && cut < 2 ? SaveVersionGate.Result.Missing : SaveVersionGate.Result.Allowed, result);
                    Assert.AreEqual(cut < 2 ? previous : current, flow?.DeliveryId ?? Guid.Empty);
                    if (flow != null) Assert.AreEqual(123, terms.grosz);
                    if (cut == 1) Assert.AreEqual(DeliveryReceipt.Status.Abandoned,
                        DeliveryReceipt.Find(company.Ledger.Read(), current).State);
                    Assert.AreEqual((existing ? 1.23m : 0m) + (cut == 3 ? 1.23m : 0m), company.Balance);
                }
                if (cut != 2) Write(2);
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        // WORKING_VALUE amounts. A paid delivery without delivery.json (pre-checkpoint save or failed
        // first checkpoint) leaves nothing open and must not lock the company.
        [TestCase(false, false), TestCase(true, false), TestCase(true, true)]
        public void PaidLedgerWithoutCheckpoint(bool marker, bool orphan)
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                var settings = EconomySettings.Load(Path.Combine(root, "economy.json"));
                var company = new CompanyProfile.Store(root, settings).Create("Test");
                var paid = company.Ledger.Accept("job", 0m);
                Assert.AreEqual(DeliveryLedger.Result.Paid, company.Ledger.ConfirmUnload(paid, 1.23m));
                if (marker) File.WriteAllText(Path.Combine(company.DirectoryPath, "dispatch.active"), "");
                var pending = orphan ? company.Ledger.Accept("job", 0m) : Guid.Empty;
                company = new CompanyProfile.Store(root, settings).Active;
                Assert.AreEqual(SaveVersionGate.Result.Missing,
                    company.Recovery.Inspect(company.Id, out _, out var flow, out _));
                Assert.IsNull(flow);
                if (orphan) Assert.AreEqual(DeliveryReceipt.Status.Abandoned,
                    DeliveryReceipt.Find(company.Ledger.Read(), pending).State);
                Assert.AreEqual(1.23m, company.Balance);
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        // WORKING_VALUE synthetic AtDock save made at the pre-S25 coordinates.
        [TestCase("dw669-palety", "Cargo24t", 775567, 589614)]
        [TestCase("jezewo-materialy", "Gross40t", 751360, 599640)]
        [TestCase("etap2-tam", "Cargo24t", 769679, 584285)]
        [TestCase("etap2-powrot", "Cargo24t", 776197, 589668)]
        public void ResumeMovedDock(string definition, string preset, double oldX, double oldY)
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                var settings = EconomySettings.Load(Path.Combine(root, "economy.json"));
                var company = new CompanyProfile.Store(root, settings).Create("Test");
                var id = company.Ledger.Accept(definition, 0m);
                var flow = new DeliveryFlow(id, definition);
                flow.TryApply(id, 0, DeliveryFlow.Event.Coupled);
                flow.TryApply(id, 1, DeliveryFlow.Event.DockReached);
                var catalog = JsonUtility.FromJson<Game.UI.Navigation.NavTripsData>(
                    Resources.Load<TextAsset>("Nav/cargo_trips.authored").text);
                var job = catalog.Find(definition);
                var data = VehicleDataAsset.LoadDefault();
                var point = new DriveCheckpoint
                {
                    version = DriveCheckpoint.CurrentVersion, regionId = job.goalTile, roadId = definition,
                    tripId = id.ToString("N"), nextRegionId = "",
                    tractor = new DriveCheckpoint.Member { east = oldX, north = oldY },
                    trailer = new DriveCheckpoint.Member { east = oldX, north = oldY - 8 }
                };
                var terms = new DeliveryRecovery.Binding
                {
                    profile = company.Id.ToString("N"), tractor = data.name, trailer = data.name,
                    definition = definition, preset = preset, leg = job.tiles.Length - 1, grosz = 123
                };
                Assert.AreEqual(SaveVersionGate.Result.Allowed, company.Recovery.AutoSave(point, flow, terms));
                var reopened = new CompanyProfile.Store(root, settings).Active;
                Assert.AreEqual(SaveVersionGate.Result.Allowed,
                    reopened.Recovery.Inspect(reopened.Id, out var saved, out var restored, out var binding));
                var active = catalog.Find(binding.definition);
                Assert.AreEqual(saved.regionId, active.tiles[binding.leg]);
                Assert.AreEqual(binding.preset, active.cargoPreset);
                Assert.AreEqual(id, restored.DeliveryId);
                Assert.AreEqual(DeliveryFlow.Stage.AtDock, restored.Current);
                Assert.AreEqual(123, binding.grosz);
                Assert.AreEqual(oldX, saved.tractor.east);
                Assert.AreEqual(oldY, saved.tractor.north);
                Assert.AreNotEqual(oldX, active.dockX);
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
        // WORKING_VALUE: synthetic checkpoint and price, no dependency on survey acceptance.
        [TestCase(false)]
        [TestCase(true)]
        public void RebindManifestAfterRestart(bool paid)
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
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
                if (paid) return;

                // WORKING_VALUE: the catalog changed after acceptance.
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic;
                typeof(NavStreamFollower).GetField("m_Resume", flags).SetValue(follower, adapter);
                var dock = yard.AddComponent<DeliveryDockAdapter>();
                typeof(DeliveryDockAdapter).GetField("navigation", flags).SetValue(dock, follower);
                typeof(DeliveryDockAdapter).GetField("truck", flags).SetValue(dock, truck);
                dock.Bind(store, new Game.UI.Navigation.NavTripData
                {
                    id = "job", cargoPreset = "Cargo24t", agreedGrosz = 999, surveyAccepted = true,
                    dockYawMeasured = true, goalTile = "r", companyId = "client", gateId = "gate",
                    dockX = 1, dockY = 1, dockWidthM = 4, dockLengthM = 17
                });
                var settlement = (RampSettlement)typeof(DeliveryDockAdapter).GetField("settlement", flags).GetValue(dock);
                var area = new DockEnvelope.Footprint(1, 1, 0, 4, 17);
                truck.Input.ParkingBrake = true;
                gate.NextSequence(); // restored AtDock consumed sequence 1
                var receipt = settlement.Confirm("r/client/gate", area, area, 0, 1).Value;
                Assert.AreEqual(1.23m, receipt.Entry.Payment);
                Assert.AreEqual(1.23m, reopened.Ledger.Read().Balance);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(yard);
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
