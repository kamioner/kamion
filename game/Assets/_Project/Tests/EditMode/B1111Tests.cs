using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1111Tests
    {
        // WORKING_VALUE: synthetic clients, payments and thresholds.
        [Test]
        public void OnlyCommonClientCrossingThresholdReportsThirdPayment()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ledger");
            try
            {
                var ledger = new DeliveryLedger(path);
                var clients = new Dictionary<string, string> { ["a"] = "A", ["b"] = "B" };
                Guid Pay(string definition)
                {
                    var id = ledger.Accept(definition, 0m);
                    Assert.That(ledger.ConfirmUnload(id, 1m), Is.EqualTo(DeliveryLedger.Result.Paid));
                    return id;
                }
                Dictionary<string, ClientUnlockEvidence> Map(int threshold)
                {
                    var snapshot = ledger.Read();
                    return new Dictionary<string, ClientUnlockEvidence>
                    {
                        ["A"] = new ClientUnlockEvidence(snapshot, clients, "A", threshold),
                        ["B"] = new ClientUnlockEvidence(snapshot, clients, "B", threshold)
                    };
                }

                Pay("b");
                Pay("a");
                var first = Map(3);
                Pay("a");
                var before = Map(3);
                var zero = Map(0);
                var third = Pay("a");
                Pay("a");
                var after = Map(3);

                var changes = ClientMilestoneChange.Compare("P", 3, before, "P", 3, after);
                Assert.That(changes.Count, Is.EqualTo(1));
                Assert.That(changes[0].ClientId, Is.EqualTo("A"));
                Assert.That(changes[0].UnlockingDeliveryId, Is.EqualTo(third));
                Assert.That(ClientMilestoneChange.Compare("P", 3, first, "P", 3, before), Is.Empty);
                Assert.That(ClientMilestoneChange.Compare("P", 3, after, "P", 3, Map(3)), Is.Empty);
                Assert.That(ClientMilestoneChange.Compare("P", 3, after, "P", 3, before), Is.Empty);
                Assert.That(ClientMilestoneChange.Compare("P", 0, zero, "P", 0, Map(0)), Is.Empty);
                Assert.That(ClientMilestoneChange.Compare("P", 3, before, "p", 3, after), Is.Empty);
                Assert.That(ClientMilestoneChange.Compare("P", 3, before, "P", 2, Map(2)), Is.Empty);

                before.Remove("A");
                Assert.That(ClientMilestoneChange.Compare("P", 3, before, "P", 3, after), Is.Empty);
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
