using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class Wave23B605Tests
    {
        // WORKING_VALUE: synthetic catalogue, thresholds and payments.
        [Test]
        public void FirstPaymentsSurviveRetryFourthPaymentAndReload()
        {
            var clients = new Dictionary<string, string>
            {
                ["route"] = "A", ["return"] = "A", ["other"] = "a", ["blank"] = " "
            };
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ledger");
            try
            {
                var ledger = new DeliveryLedger(path);
                var fourth = ledger.Accept("route", 0m);
                ledger.Accept("route", 0m);
                var second = ledger.Accept("return", 0m);
                var first = ledger.Accept("route", 0m);
                var third = ledger.Accept("route", 0m);

                ClientUnlockEvidence Check(DeliveryLedger.Snapshot snapshot, int threshold, params Guid[] ids)
                {
                    var evidence = new ClientUnlockEvidence(snapshot, clients, "A", threshold);
                    Assert.That(evidence.DeliveryIds, Is.EqualTo(ids));
                    Assert.That(evidence.Remaining, Is.EqualTo(threshold - ids.Length));
                    Assert.That(evidence.Remaining, Is.EqualTo(
                        ClientProgress.Remaining(new PaidClients(snapshot, clients), "A", threshold)));
                    return evidence;
                }

                Check(ledger.Read(), 3);
                ledger.ConfirmUnload(first, 0m);
                foreach (var route in new[] { "other", "missing", "blank" })
                    ledger.ConfirmUnload(ledger.Accept(route, 0m), 1m);
                ledger.ConfirmUnload(second, 2m);
                var before = ledger.Read();
                Check(before, 3, first, second);
                Assert.That(ledger.ConfirmUnload(first, 9m), Is.EqualTo(DeliveryLedger.Result.AlreadyPaid));
                Check(ledger.Read(), 3, first, second);
                ledger.ConfirmUnload(third, 3m);
                var unlocked = Check(ledger.Read(), 3, first, second, third);
                ledger.ConfirmUnload(fourth, 4m);
                Check(ledger.Read(), 3, first, second, third);
                var reopened = new DeliveryLedger(path).Read();
                Check(reopened, 3, first, second, third);
                Check(reopened, 1, first);
                Check(reopened, 0);
                Check(before, 3, first, second);
                Assert.Throws<NotSupportedException>(() => ((IList<Guid>)unlocked.DeliveryIds).Clear());
                Assert.Throws<ArgumentOutOfRangeException>(() => new ClientUnlockEvidence(before, clients, "A", -1));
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
