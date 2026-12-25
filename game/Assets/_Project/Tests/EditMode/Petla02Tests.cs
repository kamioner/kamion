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
        public void InterruptedBootstrapDoesNotGuessAnExistingCompany()
        {
            var store = Open();
            var existing = store.Create("A");
            string folder = Path.Combine(root, "companies");
            File.Delete(Path.Combine(folder, "active.txt"));
            File.WriteAllText(Path.Combine(folder, "bootstrap.id"), "ab");
            Assert.Throws<InvalidDataException>(() => Open().ResolveForDispatch());
            Assert.AreEqual(existing.Id, Open().Profiles().Single().Id);
            Assert.IsFalse(File.Exists(Path.Combine(folder, "active.txt")));
        }

        [TestCase("")]
        [TestCase("01234567")]
        public void InterruptedBootstrapBeforeCompanyFolderCanRetry(string fragment)
        {
            var store = Open();
            string folder = Path.Combine(root, "companies");
            File.WriteAllText(Path.Combine(folder, "bootstrap.id"), fragment);
            var id = store.ResolveForDispatch().Id;
            var reopened = Open();
            Assert.AreNotEqual(Guid.Empty, id);
            Assert.AreEqual(id, reopened.Active.Id);
            Assert.AreEqual(id, reopened.Profiles().Single().Id);
            Assert.IsFalse(File.Exists(Path.Combine(folder, "bootstrap.id")));
        }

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

        [TestCase(false)]
        [TestCase(true)]
        public void LegacyV1ArchivesOriginalAndAllowsDispatch(bool paid)
        {
            var path = Path.Combine(root, "deliveries.bin");
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write(1);
                w.Write(paid ? 5m : 0m);
                w.Write(2);
                for (int i = 0; i < 2; i++)
                {
                    w.Write(Guid.NewGuid().ToByteArray());
                    w.Write("job");
                    w.Write(paid && i == 0);
                    if (paid && i == 0) w.Write(12m);
                }
            }
            CheckMigration(path, paid, 2);
        }

        [Test]
        public void LocalLegacyCopy()
        {
            var sample = Environment.GetEnvironmentVariable("KAMION_TEST_LEGACY");
            if (string.IsNullOrEmpty(sample)) Assert.Ignore("Local fixture unavailable");
            var path = Path.Combine(root, "deliveries.bin");
            File.Copy(sample, path);
            CheckMigration(path, false, 132);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PaidOnlyMigrationProtectsBalanceBeforeFirstNewJob(bool missing)
        {
            string legacy = Path.Combine(root, "deliveries.bin");
            var id = Guid.NewGuid();
            using (var w = new BinaryWriter(File.Create(legacy)))
            {
                w.Write(1);
                w.Write(5m);
                w.Write(1);
                w.Write(id.ToByteArray());
                w.Write("job");
                w.Write(true);
                w.Write(12m);
            }
            var original = File.ReadAllBytes(legacy);
            var company = Open().ResolveForDispatch();
            Assert.AreEqual(17m, company.Balance);
            var path = Path.Combine(company.DirectoryPath, "deliveries.bin");
            if (missing) File.Delete(path);
            else
            {
                var bytes = File.ReadAllBytes(path);
                bytes[sizeof(int)] ^= 1; // Low bit of the opening balance, after the version.
                File.WriteAllBytes(path, bytes);
            }
            var reopened = Open().Active;
            Assert.AreEqual(17m, reopened.Balance);
            Assert.AreEqual(12m, DeliveryReceipt.Find(reopened.ReadDeliveries(), id).Payment);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(
                Path.Combine(company.DirectoryPath, "deliveries.v1.original")));
        }

        void CheckMigration(string path, bool paid, int count)
        {
            var bytes = File.ReadAllBytes(path);
            var prior = new DeliveryLedger(path).Read();
            Assert.AreEqual(count, prior.Deliveries.Count);
            Assert.AreEqual(paid ? 1 : count, prior.Deliveries.Count(x => !x.Payment.HasValue));
            var company = Open().ResolveForDispatch();
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(Path.Combine(company.DirectoryPath, "deliveries.v1.original")));
            Assert.IsFalse(File.Exists(path));
            var store = Open();
            Assert.AreEqual(company.Id, store.Active.Id);
            Assert.AreEqual(paid ? 17m : 0m, company.Balance);
            var entries = company.ReadDeliveries().Deliveries;
            Assert.AreEqual(paid ? count : 0, entries.Count);
            Assert.IsTrue(entries.All(x => x.IsAbandoned || x.Payment.HasValue));
            var offers = new OfferAcceptance(store, 0m);
            offers.Begin("T");
            Assert.IsTrue(offers.TryConfirm("job", "T", "Cargo24t"));
        }

        [Test]
        public void UnmarkedPendingWithoutCheckpointRequiresDispatchLock()
        {
            var company = Open().ResolveForDispatch();
            company.Ledger.Accept("a", 9m);
            company.Ledger.Accept("b", 0m);
            using (File.Create(Path.Combine(company.DirectoryPath, "dispatch.lock")))
                Assert.Throws<IOException>(() => company.Recovery.Inspect(company.Id, out _, out _, out _));
            Assert.AreEqual(Game.Core.SaveVersionGate.Result.Missing,
                company.Recovery.Inspect(company.Id, out _, out _, out _));
            Assert.IsTrue(company.ReadDeliveries().Deliveries.All(x => x.IsAbandoned));
            Assert.AreEqual(9m, company.Balance);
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
