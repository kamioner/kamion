using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1022Tests
    {
        // WORKING_VALUE: synthetic profiles, definitions and PLN.
        [Test]
        public void FilterSurvivesBothSkinChangesAndEmptyResultsWithinOneProfile()
        {
            var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            try
            {
                var ledger = new DeliveryLedger(Path.Combine(folder.FullName, "ledger"));
                foreach (var id in new[] { "A", "B" })
                    Assert.AreEqual(DeliveryLedger.Result.Paid, ledger.ConfirmUnload(ledger.Accept(id, 0m), 1m));

                var snapshot = ledger.Read();
                var map = new Dictionary<string, string>();
                PaidClients Report() => new PaidClients(snapshot, map);
                var dispatch = new OrphanFilter("p", Report());
                CollectionAssert.AreEqual(new[] { "B", "A" }, dispatch.Rows.Select(d => d.DefinitionId));
                dispatch.Select("A");
                var waybill = new OrphanFilter("p", Report(), dispatch);
                Assert.AreEqual("A", waybill.Rows.Single().DefinitionId);

                map["A"] = "X";
                var back = new OrphanFilter("p", Report(), waybill);
                Assert.IsEmpty(back.Rows);
                Assert.AreEqual("A", back.DefinitionId);
                map.Clear();
                var restored = new OrphanFilter("p", Report(), back);
                Assert.AreEqual("A", restored.Rows.Single().DefinitionId);

                back.Clear();
                Assert.IsNull(back.DefinitionId);
                Assert.AreEqual("B", back.Rows.Single().DefinitionId);
                Assert.AreEqual("A", restored.DefinitionId);
                var other = new OrphanFilter("P", Report(), restored);
                Assert.IsNull(other.DefinitionId);
                CollectionAssert.AreEqual(new[] { "B", "A" }, other.Rows.Select(d => d.DefinitionId));
            }
            finally
            {
                folder.Delete(true);
            }
        }
    }
}
