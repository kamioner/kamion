using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1213Tests
    {
        string root;
        CompanyProfile profile;

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var settings = EconomySettings.Load(Path.Combine(root, "EconomySettings.json"));
            profile = new CompanyProfile.Store(root, settings).Create("Test");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        [Test]
        public void ZeroPaymentExcludesBAndPreservesBothAIdsInLedgerOrder()
        {
            var ledger = profile.Ledger;
            var first = ledger.Accept("A", 0m);
            var paid = ledger.Accept("B", 0m);
            Assert.AreEqual(DeliveryLedger.Result.Paid, ledger.ConfirmUnload(paid, 0m));
            var last = ledger.Accept("A", 0m);

            var groups = PendingByRoute.Build(profile.ReadDeliveries());

            Assert.AreEqual(1, groups.Count);
            CollectionAssert.AreEqual(new[] { first, last }, groups["A"]);
            Assert.IsFalse(groups.Contains("B"));
        }

        [Test]
        public void EmptyLedgerHasNoGroups()
        {
            Assert.AreEqual(0, PendingByRoute.Build(profile.ReadDeliveries()).Count);
        }

        [Test]
        public void InterleavedDefinitionsAreCaseSensitive()
        {
            var ledger = profile.Ledger;
            var first = ledger.Accept("A", 0m);
            var other = ledger.Accept("a", 0m);
            var last = ledger.Accept("A", 0m);

            var groups = PendingByRoute.Build(profile.ReadDeliveries());

            Assert.AreEqual(2, groups.Count);
            CollectionAssert.AreEqual(new[] { first, last }, groups["A"]);
            CollectionAssert.AreEqual(new[] { other }, groups["a"]);
        }
    }
}
