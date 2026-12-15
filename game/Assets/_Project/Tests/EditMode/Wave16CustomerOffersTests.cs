using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;
using Gate = Game.Gameplay.CompanyDirectory.Gate;

namespace Game.Tests.EditMode
{
    public sealed class Wave16CustomerOffersTests
    {
        // WORKING_VALUE: synthetic companies with identical display names and trial payments.
        readonly Gate first = new Gate("region", "a", "1", "Depot", 1, 2, 3);
        readonly Gate second = new Gate("region", "a", "2", "Depot", 2, 3, 4);
        readonly Gate other = new Gate("region", "b", "1", "Depot", 3, 4, 5);
        string folder, path, config;
        DeliveryLedger ledger;

        [SetUp]
        public void SetUp()
        {
            folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())).FullName;
            path = Path.Combine(folder, "ledger");
            config = Path.Combine(folder, "EconomySettings.json");
            ledger = new DeliveryLedger(path);
            SetThreshold(3);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(folder, true);

        void SetThreshold(int value) => File.WriteAllText(config,
            @"{""currency"":""PLN"",""fuelPricePerLitre"":""6.50"",""companiesPerProfile"":1,
               ""reportSimulationHour"":0,""paidDeliveriesForNewOffers"":" + value + "}");

        CustomerOffers Reload() => new CustomerOffers(new DeliveryLedger(path).Read(),
            new CompanyDirectory(CompanyDirectory.Schema, new[] { first, second, other }),
            new Dictionary<string, Gate>
            {
                ["one"] = first, ["two"] = second, ["other"] = other,
                ["missing"] = new Gate("region", "a", "9", "Depot", 4, 5, 6)
            }, EconomySettings.Load(config));

        Guid Pay(string definition)
        {
            var id = ledger.Accept(definition, 0m);
            Assert.AreEqual(DeliveryLedger.Result.Paid, ledger.ConfirmUnload(id, 10m));
            return id;
        }

        [Test]
        public void ThirdSettlementUnlocksOnlyItsCompanyAfterRestart()
        {
            Pay("one");
            var id = Pay("one");
            Assert.AreEqual(DeliveryLedger.Result.AlreadyPaid, ledger.ConfirmUnload(id, 10m));
            Pay("other");
            Pay("missing");
            Pay("unknown");
            var pending = ledger.Accept("two", 0m);
            var before = Reload();
            Assert.AreEqual(2, before.PaidCount("a"));
            Assert.IsFalse(before.IsUnlocked("a"));
            Assert.AreEqual(DeliveryLedger.Result.Paid, ledger.ConfirmUnload(pending, 10m));
            var after = Reload();
            Assert.AreEqual(3, after.PaidCount("a"));
            Assert.IsTrue(after.IsUnlocked("a"));
            Assert.AreEqual(1, after.PaidCount("b"));
            Assert.IsFalse(after.IsUnlocked("b"));
        }

        [Test]
        public void ExternalThresholdReevaluatesExistingReceipts()
        {
            Pay("one");
            Pay("two");
            Assert.IsFalse(Reload().IsUnlocked("a"));
            SetThreshold(2);
            Assert.IsTrue(Reload().IsUnlocked("a"));
            Pay("one");
            Assert.IsTrue(Reload().IsUnlocked("a"));
            SetThreshold(4);
            Assert.IsFalse(Reload().IsUnlocked("a"));
        }
    }
}
