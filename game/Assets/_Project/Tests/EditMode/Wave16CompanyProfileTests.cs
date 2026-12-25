using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Gameplay;
using NUnit.Framework;
using Result = Game.Core.SaveVersionGate.Result;

namespace Game.Tests
{
    // Fixture amounts, times, positions and names are WORKING_VALUE.
    public sealed class Wave16CompanyProfileTests
    {
        string root;
        CompanyProfile.Store Restart() =>
            new CompanyProfile.Store(root, EconomySettings.Load(Path.Combine(root, "settings.json")));

        [SetUp]
        public void Setup()
        {
            root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
            File.WriteAllText(Path.Combine(root, "settings.json"),
                @"{""currency"":""PLN"",""fuelPricePerLitre"":""5"",""paidDeliveriesForNewOffers"":3,
                   ""companiesPerProfile"":1,""reportSimulationHour"":0}");
        }

        [TearDown]
        public void Cleanup() => Directory.Delete(root, true);

        static Guid Drive(CompanyProfile company, Guid receipt, int litres)
        {
            var id = company.Ledger.Accept("job", 100m);
            var point = new DriveCheckpoint
            {
                version = DriveCheckpoint.CurrentVersion, regionId = "r", roadId = "s",
                tripId = id.ToString(), lane = 1,
                tractor = new DriveCheckpoint.Member { east = 123456.125 },
                trailer = new DriveCheckpoint.Member { north = 42.5 }
            };
            var flow = new DeliveryFlow(id, "job");
            flow.TryApply(id, 0, DeliveryFlow.Event.Coupled);
            Assert.AreEqual(Result.Allowed, company.Recovery.AutoSave(point, flow));
            company.Fuel.Purchase(receipt, id, 10, 50, 0, litres);
            return id;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SecondTripSurvivesPrimaryLedgerLoss(bool missing)
        {
            var store = Restart();
            var company = store.Create("Firma");
            var first = company.Ledger.Accept("job", 100m);
            Assert.AreEqual(DeliveryLedger.Result.Paid, company.Ledger.ConfirmUnload(first, 12m));
            var offers = new OfferAcceptance(store, 0m);
            offers.Begin("T");
            Assert.IsTrue(offers.TryConfirm("job", "T", "Cargo24t"));
            var id = offers.Active.DeliveryId;
            var point = new DriveCheckpoint
            {
                version = DriveCheckpoint.CurrentVersion, regionId = "r", roadId = "job",
                tripId = id.ToString("N"), nextRegionId = ""
            };
            var binding = new DeliveryRecovery.Binding
            {
                profile = company.Id.ToString("N"), tractor = "a", trailer = "b",
                definition = "job", preset = "Cargo24t", grosz = 123
            };
            Assert.AreEqual(Result.Allowed, company.Recovery.AutoSave(point, offers.Active, binding));
            string path = Path.Combine(company.DirectoryPath, "deliveries.bin");
            if (missing) File.Delete(path);
            else File.WriteAllBytes(path, new byte[1]);
            var reopened = Restart().Active;
            Assert.AreEqual(Result.Allowed,
                reopened.Recovery.Inspect(reopened.Id, out _, out var flow, out var saved));
            Assert.AreEqual(id, flow.DeliveryId);
            Assert.AreEqual(123, saved.grosz);
            Assert.AreEqual(112m, reopened.Balance);
            Assert.AreEqual(DeliveryLedger.Result.Paid, reopened.Ledger.ConfirmUnload(id, 1.23m));
            Assert.AreEqual(DeliveryLedger.Result.AlreadyPaid, Restart().Active.Ledger.ConfirmUnload(id, 1.23m));
            Assert.AreEqual(113.23m, Restart().Active.Balance);
        }

        static void Verify(CompanyProfile company, Guid trip, decimal balance)
        {
            Assert.AreEqual(balance, company.Balance);
            Assert.AreEqual(trip, company.Ledger.Read().Deliveries.Single().Id);
            Assert.AreEqual(trip, company.Fuel.Read().Costs.Single().DeliveryId);
            Assert.AreEqual(Result.Allowed, company.Recovery.Restore(out var point, out var flow));
            Assert.AreEqual(trip.ToString(), point.tripId);
            Assert.AreEqual(trip, flow.DeliveryId);
        }

        [Test]
        public void SameNameAndReceiptKeyRemainIndependentAcrossRestarts()
        {
            var store = Restart();
            Assert.IsNull(store.Active);
            var receipt = Guid.NewGuid();
            var a = store.Create("Firma");
            var first = Drive(a, receipt, 2);
            var b = store.Create("Firma");
            Assert.AreNotEqual(a.Id, b.Id);
            Assert.AreEqual(Result.Missing, b.Recovery.Restore(out _, out _));
            Assert.IsEmpty(b.Fuel.Read().Costs);
            Assert.IsEmpty(b.ReadDeliveries().Deliveries);
            Assert.AreEqual(0m, b.Balance);
            var second = Drive(b, receipt, 4);
            Assert.AreEqual(DeliveryLedger.Result.Paid, a.Ledger.ConfirmUnload(first, 30m));
            store = Restart();
            CollectionAssert.AreEquivalent(new[] { a.Id, b.Id }, store.Profiles().Select(p => p.Id));
            Verify(store.Active, second, 80m);
            store.SwitchTo(a.Id);
            Verify(store.Active, first, 120m);
            Verify(Restart().Active, first, 120m);
            Verify(Restart().SwitchTo(b.Id), second, 80m);
        }

        [Test]
        public void InvalidSelectionPreservesActiveAndNameIsNeverAPath()
        {
            var store = Restart();
            var profile = store.Create("../Firma");
            Assert.AreEqual(profile.Id.ToString("N"), Path.GetFileName(profile.DirectoryPath));
            Assert.Throws<ArgumentException>(() => store.Create(" "));
            Assert.Throws<KeyNotFoundException>(() => store.SwitchTo(Guid.NewGuid()));
            Assert.AreSame(profile, store.Active);
            Assert.AreEqual(profile.Id, Restart().Active.Id);
        }
    }
}
