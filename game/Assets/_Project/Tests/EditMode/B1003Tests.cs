using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1003Tests
    {
        // WORKING_VALUE: synthetic definitions, clients and payments in PLN.
        [Test]
        public void RestoringOneDefinitionOnlyChangesTheNewReport()
        {
            var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            try
            {
                var ledger = new DeliveryLedger(Path.Combine(folder.FullName, "ledger"));
                Guid Pay(string definition, decimal payment)
                {
                    var id = ledger.Accept(definition, 0m);
                    Assert.AreEqual(DeliveryLedger.Result.Paid, ledger.ConfirmUnload(id, payment));
                    return id;
                }

                var first = Pay("B", 10m);
                var middle = Pay("A", 20m);
                var last = Pay("B", 30m);
                ledger.Accept("B", 0m);
                var snapshot = ledger.Read();
                var map = new Dictionary<string, string> { ["A"] = "X", ["B"] = "Y" };
                map.Remove("A");
                map.Remove("B");
                var before = new PaidClients(snapshot, map);

                map["A"] = "X";
                var after = new PaidClients(snapshot, map);
                var expected = new[] { last, first };
                CollectionAssert.AreEqual(expected, after.Orphans.Select(d => d.Id));
                CollectionAssert.AreEqual(expected, after.OrphansForDefinition("B").Select(d => d.Id));
                Assert.IsEmpty(after.OrphansForDefinition("A"));
                Assert.AreEqual(20m, after.Clients.Single().TotalPln);

                CollectionAssert.AreEqual(expected, before.OrphansForDefinition("B").Select(d => d.Id));
                Assert.AreEqual(middle, before.OrphansForDefinition("A").Single().Id);
                Assert.IsEmpty(before.OrphansForDefinition("b"));
                CollectionAssert.AreEqual(new[] { last, middle, first }, before.Orphans.Select(d => d.Id));
                Assert.IsEmpty(before.Clients);
            }
            finally
            {
                folder.Delete(true);
            }
        }
    }
}
