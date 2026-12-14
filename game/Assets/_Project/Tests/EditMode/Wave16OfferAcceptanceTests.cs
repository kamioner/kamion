using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class Wave16OfferAcceptanceTests
    {
        // WORKING_VALUE: synthetic map choices, trailer IDs and opening balance.
        string directory, path;
        OfferAcceptance offers;
        DeliveryLedger ledger;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, "ledger.bin");
            ledger = new DeliveryLedger(path);
            offers = new OfferAcceptance(ledger, 0m);
            offers.Begin("A");
        }

        [TearDown]
        public void TearDown() => Directory.Delete(directory, true);

        bool Confirm() => offers.TryConfirm("route", "A", "Cargo24t");

        [Test]
        public void DoubleConfirmationKeepsOneDeliveryEvenAfterRefresh()
        {
            Assert.IsTrue(Confirm());
            var flow = offers.Active;
            Assert.IsFalse(Confirm());
            offers.Begin("A");
            Assert.IsFalse(Confirm());
            Assert.AreSame(flow, offers.Active);
            var entries = ledger.Read().Deliveries;
            Assert.AreEqual(1, entries.Count);
            Assert.AreEqual(entries[0].Id, flow.DeliveryId);
            Assert.AreEqual("route", entries[0].DefinitionId);
            Assert.AreEqual("route", flow.DefinitionId);
            Assert.AreEqual(DeliveryFlow.Stage.AwaitingCoupling, flow.Current);
            Assert.AreEqual("A", offers.TrailerId);
            Assert.AreEqual("Cargo24t", offers.CargoPreset);
        }

        [Test]
        public void CancelRejectsDelayedClickWithoutCreatingLedger()
        {
            offers.Cancel();
            Assert.IsFalse(Confirm());
            Assert.IsNull(offers.Active);
            Assert.IsEmpty(Directory.GetFiles(directory));
        }

        [Test]
        public void NewScanAfterUnloadCanReuseDefinition()
        {
            Assert.IsTrue(Confirm());
            var flow = offers.Active;
            var id = flow.DeliveryId;
            flow.TryApply(id, 0, DeliveryFlow.Event.Coupled);
            flow.TryApply(id, 1, DeliveryFlow.Event.DockReached);
            flow.TryApply(id, 2, DeliveryFlow.Event.UnloadConfirmed);
            Assert.IsFalse(Confirm());
            offers.Begin("B");
            Assert.IsTrue(offers.TryConfirm("route", "B", "Gross40t"));
            Assert.AreNotEqual(id, offers.Active.DeliveryId);
            Assert.AreEqual("B", offers.TrailerId);
            Assert.AreEqual("Gross40t", offers.CargoPreset);
            var entries = ledger.Read().Deliveries;
            Assert.AreEqual(2, entries.Count);
            Assert.AreEqual(offers.Active.DeliveryId, entries[1].Id);
        }

        [TestCase("route", "B", "Cargo24t")]
        [TestCase("", "A", "Cargo24t")]
        [TestCase("route", "A", null)]
        public void InvalidChoiceDoesNotWrite(string definition, string trailer, string preset)
        {
            Assert.IsFalse(offers.TryConfirm(definition, trailer, preset));
            Assert.IsNull(offers.Active);
            Assert.IsEmpty(Directory.GetFiles(directory));
        }

        [Test]
        public void LockedLedgerAllowsRetry()
        {
            using (File.Create(path + ".lock"))
                Assert.Throws<IOException>(() => Confirm());
            Assert.IsNull(offers.Active);
            Assert.IsTrue(Confirm());
            Assert.AreEqual(1, ledger.Read().Deliveries.Count);
        }
    }
}
