using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1212Tests
    {
        // WORKING_VALUE: each character in paid represents one settled delivery.
        [TestCase(3, "BBAACCCD", "BACD", "AB")]
        [TestCase(3, "BBAACCCD", "C", "")]
        [TestCase(5, "aaZZb", "baZ", "Za")]
        [TestCase(0, "A", "A", "")]
        [TestCase(3, "", "", "")]
        public void FindsAllNearestClientsInOrdinalOrder(int threshold, string paid, string clients, string expected)
        {
            var evidence = new Dictionary<string, ClientUnlockEvidence>();
            if (clients.Length > 0)
            {
                var snapshot = Settle(paid);
                var definitions = new Dictionary<string, string>();
                foreach (char id in clients)
                    definitions.Add(id.ToString(), id.ToString());
                foreach (string id in definitions.Keys)
                    evidence.Add(id, new ClientUnlockEvidence(snapshot, definitions, id, threshold));
            }

            var expectedIds = Array.ConvertAll(expected.ToCharArray(), id => id.ToString());
            Assert.That(NextClientMilestone.Find(evidence), Is.EqualTo(expectedIds));
        }

        static DeliveryLedger.Snapshot Settle(string paid)
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ledger");
            try
            {
                var ledger = new DeliveryLedger(path);
                foreach (char id in paid)
                {
                    var delivery = ledger.Accept(id.ToString(), 0m);
                    Assert.That(ledger.ConfirmUnload(delivery, 1m), Is.EqualTo(DeliveryLedger.Result.Paid));
                }
                return ledger.Read();
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".lock");
                File.Delete(path + ".tmp");
            }
        }
    }
}
