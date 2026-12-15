using System;
using System.IO;
using Game.Core;
using Game.Gameplay;
using NUnit.Framework;
using Result = Game.Core.SaveVersionGate.Result;

namespace Game.Tests
{
    // All fixture amounts, positions and identifiers are WORKING_VALUE.
    public sealed class Wave16DeliveryRecoveryTests
    {
        string directory;
        string LedgerPath => Path.Combine(directory, "deliveries.bin");
        string SavePath => Path.Combine(directory, DeliveryRecovery.FileName);
        DeliveryLedger ledger;
        DeliveryRecovery session;
        DeliveryFlow flow;
        DriveCheckpoint point;

        [SetUp]
        public void Start()
        {
            directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            ledger = new DeliveryLedger(LedgerPath);
            var id = ledger.Accept("job", 50m);
            flow = new DeliveryFlow(id, "job");
            flow.TryApply(id, 0, DeliveryFlow.Event.Coupled);
            flow.TryApply(id, 1, DeliveryFlow.Event.DockReached);
            point = new DriveCheckpoint
            {
                version = DriveCheckpoint.CurrentVersion, regionId = "r", roadId = "s",
                tripId = id.ToString(), lane = 1,
                tractor = new DriveCheckpoint.Member { east = 123456.125 },
                trailer = new DriveCheckpoint.Member { north = 42.5 }
            };
            session = new DeliveryRecovery(directory);
            Assert.AreEqual(Result.Allowed, session.AutoSave(point, flow));
        }

        [TearDown]
        public void Clean() => Directory.Delete(directory, true);

        [TestCase(false, 25)]
        [TestCase(true, 25)]
        [TestCase(false, 0)]
        [TestCase(true, 0)]
        public void InterruptAtPayment(bool after, int amount)
        {
            var id = flow.DeliveryId;
            var bytes = File.ReadAllBytes(SavePath);
            Assert.Throws<OperationCanceledException>(() =>
            {
                if (!after) throw new OperationCanceledException();
                Assert.AreEqual(DeliveryLedger.Result.Paid, ledger.ConfirmUnload(id, amount));
                throw new OperationCanceledException();
            });
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(SavePath));
            var fresh = new DeliveryRecovery(directory);
            var book = new DeliveryLedger(LedgerPath);
            Assert.AreEqual(Result.Allowed, fresh.Restore(out var saved, out var resumed));
            Assert.AreEqual(id, resumed.DeliveryId);
            Assert.AreEqual(point.ToJson(), saved.ToJson());
            Assert.AreEqual(after ? DeliveryFlow.Stage.Unloaded : DeliveryFlow.Stage.AtDock, resumed.Current);
            if (!after)
            {
                Assert.AreEqual(DeliveryLedger.Result.Paid, book.ConfirmUnload(id, amount));
                Assert.IsTrue(resumed.TryApply(id, 2, DeliveryFlow.Event.UnloadConfirmed));
            }
            Assert.AreEqual(DeliveryLedger.Result.AlreadyPaid, book.ConfirmUnload(id, 999m));
            Assert.AreEqual(Result.Allowed, fresh.AutoSave(saved, resumed));
            Assert.AreEqual(Result.Allowed, new DeliveryRecovery(directory).Restore(out _, out var closed));
            Assert.AreEqual(DeliveryFlow.Stage.Unloaded, closed.Current);
            var state = new DeliveryLedger(LedgerPath).Read();
            Assert.AreEqual(50m + amount, state.Balance);
            Assert.AreEqual(1, state.Deliveries.Count);
            Assert.AreEqual((decimal)amount, DeliveryReceipt.Find(state, id).Payment);
        }

        [TestCase("1", Result.Allowed)]
        [TestCase("2", Result.Future)]
        [TestCase(null, Result.Missing)]
        [TestCase("0", Result.Unsupported)]
        [TestCase("null", Result.Invalid)]
        public void CheckAgainBeforeAutoSave(string version, Result expected)
        {
            const string header = "\"version\":1,";
            var json = File.ReadAllText(SavePath);
            StringAssert.Contains(header, json);
            File.WriteAllText(SavePath, json.Replace(header,
                version == null ? "" : "\"version\":" + version + ","));
            var original = File.ReadAllBytes(SavePath);
            var book = File.ReadAllBytes(LedgerPath);
            Assert.AreEqual(expected, new DeliveryRecovery(directory).Restore(out _, out _));
            point.lane++;
            Assert.AreEqual(expected, session.AutoSave(point, flow));
            CollectionAssert.AreEqual(book, File.ReadAllBytes(LedgerPath));
            if (expected == Result.Allowed)
                CollectionAssert.AreNotEqual(original, File.ReadAllBytes(SavePath));
            else
                CollectionAssert.AreEqual(original, File.ReadAllBytes(SavePath));
        }

        [Test]
        public void AnotherReceiptForSameDefinitionCannotCloseTrip()
        {
            var other = ledger.Accept("job", 0m);
            ledger.ConfirmUnload(other, 0m);
            point.tripId = other.ToString();
            Assert.AreEqual(Result.Invalid, session.AutoSave(point, flow));
            Assert.AreEqual(Result.Allowed, session.Restore(out _, out var resumed));
            Assert.AreEqual(DeliveryFlow.Stage.AtDock, resumed.Current);
        }
    }
}
