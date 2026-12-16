using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1002Tests
    {
        // WORKING_VALUE: synthetic routes, payments and thresholds.
        [Test]
        public void UnlockingDeliveryFollowsPaymentOrderAndSurvivesLaterPayments()
        {
            var clients = new Dictionary<string, string> { ["a"] = "A", ["b"] = "B" };
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ledger");
            try
            {
                var ledger = new DeliveryLedger(path);
                Guid? Unlock(int threshold) =>
                    new ClientUnlockEvidence(ledger.Read(), clients, "A", threshold).UnlockingDeliveryId;

                var fourth = ledger.Accept("a", 0m);
                var first = ledger.Accept("a", 0m);
                ledger.ConfirmUnload(first, 1m);
                ledger.ConfirmUnload(ledger.Accept("b", 0m), 1m);
                Assert.That(ledger.ConfirmUnload(first, 1m), Is.EqualTo(DeliveryLedger.Result.AlreadyPaid));
                ledger.Accept("a", 0m); // Unpaid.
                var second = ledger.Accept("a", 0m);
                ledger.ConfirmUnload(second, 0m);
                Assert.That(Unlock(3), Is.Null);

                var third = ledger.Accept("a", 0m);
                ledger.ConfirmUnload(third, 1m);
                Assert.That(Unlock(3), Is.EqualTo(third));
                ledger.ConfirmUnload(fourth, 1m);
                Assert.That(Unlock(3), Is.EqualTo(third));
                Assert.That(Unlock(0), Is.Null);
                Assert.That(Unlock(2), Is.EqualTo(second));
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".tmp");
                File.Delete(path + ".lock");
            }
        }
    }
}
