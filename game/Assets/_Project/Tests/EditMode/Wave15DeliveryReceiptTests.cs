using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class Wave15DeliveryReceiptTests
    {
        // WORKING_VALUE: synthetic definition, opening balance and payments.
        const string Definition = "test-route";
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

        [TestCase(12345)]
        [TestCase(0)]
        public void Reopen_OnlySettledGuidHasPayment_FileUnchanged(int cents)
        {
            decimal payment = cents / 100m;
            var paid = ledger.Accept(Definition, 700m);
            var pending = ledger.Accept(Definition, 700m);
            Assert.That(ledger.ConfirmUnload(paid, payment), Is.EqualTo(DeliveryLedger.Result.Paid));

            var before = File.ReadAllBytes(path);
            var modified = File.GetLastWriteTimeUtc(path);
            var snapshot = new DeliveryLedger(path).Read();
            Check(snapshot, paid, DeliveryReceipt.Status.Paid, payment);
            Check(snapshot, pending, DeliveryReceipt.Status.Pending, null);
            Check(snapshot, Guid.NewGuid(), DeliveryReceipt.Status.UnknownDelivery, null);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
            Assert.That(File.GetLastWriteTimeUtc(path), Is.EqualTo(modified));
        }

        [Test]
        public void Lookup_UsesSuppliedSnapshotAndOriginalPaymentAfterRetry()
        {
            var id = ledger.Accept(Definition, 100m);
            var before = ledger.Read();
            ledger.ConfirmUnload(id, 12.34m);
            var reopened = new DeliveryLedger(path);
            Assert.That(reopened.ConfirmUnload(id, 99m), Is.EqualTo(DeliveryLedger.Result.AlreadyPaid));
            Check(before, id, DeliveryReceipt.Status.Pending, null);
            Check(reopened.Read(), id, DeliveryReceipt.Status.Paid, 12.34m);
        }

        static void Check(DeliveryLedger.Snapshot snapshot, Guid id, DeliveryReceipt.Status state, decimal? payment)
        {
            var receipt = DeliveryReceipt.Find(snapshot, id);
            Assert.That(receipt.DeliveryId, Is.EqualTo(id));
            Assert.That(receipt.State, Is.EqualTo(state));
            Assert.That(receipt.Payment, Is.EqualTo(payment));
        }
    }
}
