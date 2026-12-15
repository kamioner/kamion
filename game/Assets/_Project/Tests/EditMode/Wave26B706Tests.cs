using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;
using Gate = Game.Gameplay.CompanyDirectory.Gate;

namespace Game.Tests.EditMode
{
    public sealed class Wave26B706Tests
    {
        // WORKING_VALUE: synthetic gates, identical labels, payments and offer scans.
        string folder;
        DeliveryLedger ledger;
        CompanyDirectory directory;
        Dictionary<string, Gate> destinations;
        EconomySettings settings;

        [SetUp]
        public void SetUp()
        {
            folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())).FullName;
            ledger = new DeliveryLedger(Path.Combine(folder, "ledger"));
            settings = EconomySettings.Load(Path.Combine(folder, "absent.json"));
            destinations = new Dictionary<string, Gate>
            {
                ["old"] = new Gate("region", "a", "1", "Depot", 1, 2, 3),
                ["new"] = new Gate("region", "a", "2", "Depot", 2, 3, 4),
                ["other"] = new Gate("region", "b", "1", "Depot", 3, 4, 5)
            };
            directory = new CompanyDirectory(CompanyDirectory.Schema, destinations.Values);
            destinations["missing"] = new Gate("region", "a", "9", "Depot", 4, 5, 6);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(folder, true);

        DeliveryReceipt Settle(Guid id)
        {
            Assert.AreEqual(DeliveryLedger.Result.Paid, ledger.ConfirmUnload(id, 10m));
            return DeliveryReceipt.Find(ledger.Read(), id);
        }

        DeliveryReceipt Pay(string definition) => Settle(ledger.Accept(definition, 0m));

        ReceiptOfferReturn Open(DeliveryReceipt receipt, params string[] scan)
        {
            bool enabled = ReceiptOfferReturn.TryCreate(receipt, ledger.Read(), directory,
                destinations, settings, scan, out var action);
            Assert.AreEqual(enabled, action != null);
            return action;
        }

        [Test]
        public void ThirdPaymentRefreshesOffersAndReopeningDoesNotWrite()
        {
            Pay("old");
            Assert.IsNull(Open(Pay("old"), "new"));
            var id = ledger.Accept("old", 0m);
            var pending = DeliveryReceipt.Find(ledger.Read(), id);
            Assert.IsNull(Open(pending, "new"));
            var paid = Settle(id);
            Assert.IsNull(Open(pending, "new"));
            var action = Open(paid, "other", "missing", "unknown", "new");
            Assert.AreEqual("a", action.CompanyId);
            CollectionAssert.AreEqual(new[] { "new" }, action.AvailableDefinitionIds);
            Assert.IsNull(Open(paid));
            Assert.IsNull(Open(paid, "other"));
            CollectionAssert.AreEqual(new[] { "old" }, Open(paid, "old").AvailableDefinitionIds);
            Assert.AreEqual(30m, ledger.Read().Balance);
            Assert.AreEqual(3, ledger.Read().Deliveries.Count);
        }

        [Test]
        public void RequiresPaidEntryInActiveLedgerAndRegisteredRecipient()
        {
            var foreign = Pay("old");
            ledger = new DeliveryLedger(Path.Combine(folder, "second"));
            Pay("old");
            Pay("old");
            Pay("old");
            Assert.IsNull(Open(foreign, "new"));
            Assert.IsNull(Open(Pay("other"), "new", "other"));
            Assert.IsNull(Open(Pay("missing"), "new"));
            Assert.IsNull(Open(Pay("unknown"), "new"));
        }
    }
}
