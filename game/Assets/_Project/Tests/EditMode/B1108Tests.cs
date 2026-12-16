using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1108Tests
    {
        // WORKING_VALUE: synthetic profiles, definitions and payments in PLN.
        [Test]
        public void CountsUniqueIdsAcrossFilterChangesAndRejectsForeignRowsOrProfiles()
        {
            var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            try
            {
                var ledger = new DeliveryLedger(Path.Combine(folder.FullName, "ledger"));
                var map = new Dictionary<string, string>();
                OrphanFilter Report() => new OrphanFilter("p", new PaidClients(ledger.Read(), map));
                void Pay(string definition) =>
                    Assert.AreEqual(DeliveryLedger.Result.Paid, ledger.ConfirmUnload(ledger.Accept(definition, 0m), 1m));

                Pay("C");
                Pay("B");
                Pay("A");
                var filter = Report();
                var full = filter.Rows;
                filter.Select("A");
                var a = filter.Rows[0];
                var repeated = new OrphanFilterCount("p", full, "p", new[] { a, a });
                Assert.AreEqual(1, repeated.Visible);
                Assert.AreEqual(2, repeated.Hidden);

                filter.Clear();
                var cleared = new OrphanFilterCount("p", full, "p", filter.Rows);
                Assert.AreEqual(3, cleared.Visible);
                Assert.AreEqual(0, cleared.Hidden);
                Assert.Throws<ArgumentException>(() => new OrphanFilterCount("p", full, "P", full));

                filter.Select("X");
                var empty = new OrphanFilterCount("p", full, "p", filter.Rows);
                Assert.AreEqual(0, empty.Visible);
                Assert.AreEqual(3, empty.Hidden);

                Pay("D");
                var d = Report().Rows[0];
                Assert.Throws<ArgumentException>(() => new OrphanFilterCount("p", full, "p", new[] { a, d }));

                Pay("A");
                var anotherA = Report().Rows[0];
                Assert.Throws<ArgumentException>(() => new OrphanFilterCount("p", full, "p", new[] { anotherA }));
                var distinct = new OrphanFilterCount("p", new[] { a, a, anotherA }, "p", new[] { a });
                Assert.AreEqual(1, distinct.Visible);
                Assert.AreEqual(1, distinct.Hidden);
            }
            finally
            {
                folder.Delete(true);
            }
        }
    }
}
