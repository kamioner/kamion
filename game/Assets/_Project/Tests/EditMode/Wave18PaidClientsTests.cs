using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class Wave18PaidClientsTests
    {
        // WORKING_VALUE: all IDs, amounts and event sequences are synthetic.
        string directory;
        string path;
        DeliveryLedger ledger;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            path = Path.Combine(directory, "ledger");
            ledger = new DeliveryLedger(path);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void ReopenedLedger_GroupsByLastPaymentWithoutChangingBalanceOrFile()
        {
            var map = new Dictionary<string, string>
            {
                ["a1"] = "A", ["a2"] = "A", ["b"] = "B", ["pending"] = "C"
            };
            var last = ledger.Accept("a2", 100m);
            var first = ledger.Accept("a1", 100m);
            var other = ledger.Accept("b", 100m);
            var missing = ledger.Accept("removed", 100m);
            ledger.ConfirmUnload(first, 10.25m);
            ledger.ConfirmUnload(other, 7m);
            ledger.ConfirmUnload(missing, 3m);
            ledger.ConfirmUnload(last, 2.50m);
            ledger.Accept("pending", 100m);
            Assert.AreEqual(DeliveryLedger.Result.AlreadyPaid, ledger.ConfirmUnload(other, 99m));

            var snapshot = new DeliveryLedger(path).Read();
            var before = File.ReadAllBytes(path);
            Assert.AreEqual(5, snapshot.Deliveries.Count);
            Assert.AreEqual(122.75m, snapshot.Balance);

            var history = new PaidClients(snapshot, map);

            Assert.AreEqual(2, history.Clients.Count);
            Assert.AreEqual("A", history.Clients[0].ClientId);
            Assert.AreEqual(2, history.Clients[0].DeliveryCount);
            Assert.AreEqual(12.75m, history.Clients[0].TotalPln);
            Assert.AreEqual("B", history.Clients[1].ClientId);
            Assert.AreEqual(1, history.Clients[1].DeliveryCount);
            Assert.AreEqual(7m, history.Clients[1].TotalPln);
            Assert.AreEqual(1, history.Orphans.Count);
            Assert.AreEqual(missing, history.Orphans[0].Id);
            Assert.AreEqual(3m, history.Orphans[0].Payment);
            Assert.AreEqual(122.75m, snapshot.Balance);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
        }

        [Test]
        public void ZeroPaymentCountsAndUnmappedPendingDeliveryIsNotAnOrphan()
        {
            var map = new Dictionary<string, string> { ["free"] = "A", ["blank"] = " " };
            var free = ledger.Accept("free", 0m);
            var blank = ledger.Accept("blank", 0m);
            ledger.Accept("unknown", 0m);
            var pending = ledger.Read();
            ledger.ConfirmUnload(free, 0m);
            ledger.ConfirmUnload(blank, 1m);

            var old = new PaidClients(pending, map);
            Assert.IsEmpty(old.Clients);
            Assert.IsEmpty(old.Orphans);
            var current = new PaidClients(ledger.Read(), map);
            Assert.AreEqual(1, current.Clients.Count);
            Assert.AreEqual("A", current.Clients[0].ClientId);
            Assert.AreEqual(0m, current.Clients[0].TotalPln);
            Assert.AreEqual(1, current.Orphans.Count);
            Assert.AreEqual(blank, current.Orphans[0].Id);
        }
    }
}
