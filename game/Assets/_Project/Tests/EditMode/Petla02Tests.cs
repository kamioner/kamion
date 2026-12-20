using System;
using System.IO;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE synthetic jobs and payments.
    public sealed class Petla02Tests
    {
        string root;
        CompanyProfile.Store Open() => new CompanyProfile.Store(root, EconomySettings.Load());

        [SetUp]
        public void Setup() => root = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;

        [TearDown]
        public void Cleanup() => Directory.Delete(root, true);

        [Test]
        public void DoubleClickAndRestartKeepOneIdAndLockSelectionUntilPaid()
        {
            var store = Open();
            var stale = Open();
            var other = store.Create("B");
            var company = store.Create("A");
            var offers = new OfferAcceptance(store, 0m);
            offers.Begin("T");
            Assert.IsTrue(offers.TryConfirm("job", "T", "Cargo24t"));
            Assert.IsFalse(offers.TryConfirm("job", "T", "Cargo24t"));
            Assert.AreSame(company, offers.Profile);
            var id = offers.Active.DeliveryId;
            Assert.Throws<InvalidOperationException>(() => store.SwitchTo(other.Id));
            Assert.Throws<InvalidOperationException>(() => stale.SwitchTo(other.Id));
            store = Open();
            Assert.Throws<InvalidOperationException>(() => store.Create("C"));
            Assert.AreEqual(2, store.Profiles().Count());
            var retry = new OfferAcceptance(store, 0m);
            retry.Begin("T");
            Assert.IsFalse(retry.TryConfirm("job", "T", "Cargo24t"));
            Assert.AreEqual(id, store.Active.ReadDeliveries().Deliveries.Single().Id);
            Assert.AreEqual(DeliveryLedger.Result.Paid, offers.Profile.Ledger.ConfirmUnload(id, 12m));
            Assert.AreEqual(12m, store.Active.Balance);
            var b = store.SwitchTo(other.Id);
            Assert.AreEqual(0m, b.Balance);
            Assert.IsEmpty(b.ReadDeliveries().Deliveries);
            Assert.IsFalse(retry.TryConfirm("job", "T", "Cargo24t"));
            Assert.IsEmpty(b.ReadDeliveries().Deliveries);
        }

        [TestCase("deliveries.bin")]
        [TestCase("deliveries.bin.bak")]
        public void LegacyWithoutSelectionIsNeverAssigned(string file)
        {
            var path = Path.Combine(root, file);
            new DeliveryLedger(path).Accept("old", 0m);
            var original = File.ReadAllBytes(path);
            var store = Open();
            Assert.Throws<InvalidDataException>(() => store.ResolveForDispatch());
            Assert.IsNull(store.Active);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(path));
        }

        [Test]
        public void MissingSelectionDoesNotGuessBetweenCompanies()
        {
            var store = Open();
            store.Create("A");
            store.Create("B");
            File.Delete(Path.Combine(root, "companies", "active.txt"));
            Assert.Throws<InvalidDataException>(() => Open().ResolveForDispatch());
        }
    }
}
