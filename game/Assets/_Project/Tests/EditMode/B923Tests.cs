using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;
using Visit = Game.Gameplay.DeliveryReceipt.Visit;

namespace Game.Tests.EditMode
{
    public sealed class B923Tests
    {
        // WORKING_VALUE: synthetic route, delivery and PLN amounts.
        [Test]
        public void ArchivedLoopKeepsLabelsAndMatchesOnlyItsProfileAndDirection()
        {
            var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            try
            {
                var ledger = new DeliveryLedger(Path.Combine(root.FullName, "ledger"));
                var id = ledger.Accept("job", 0m);
                ledger.ConfirmUnload(id, 10m);
                var profile = Guid.NewGuid();
                var visits = new List<Visit>
                {
                    new Visit("b", "Białystok"), new Visit("s8", "S8"), new Visit("t", "Tykocin"),
                    new Visit("b", "Białystok"), new Visit("s8", "S8")
                };
                var receipt = DeliveryReceipt.Find(ledger.Read(), id).WithRoute(profile, visits);
                visits.Clear();

                var route = new[] { "b", "s8", "t", "b", "s8" };
                Assert.AreEqual(10m, receipt.Payment);
                Assert.AreEqual(DeliveryReceipt.Status.Paid, receipt.State);
                Assert.AreEqual("Tykocin", receipt.Visits[2].Label);
                Assert.IsTrue(CompanyDirectory.MatchesRoute(receipt, profile, route));
                Assert.IsFalse(CompanyDirectory.MatchesRoute(receipt, Guid.NewGuid(), route));
                Assert.IsFalse(CompanyDirectory.MatchesRoute(receipt, profile, new[] { "b", "s8", "t" }));
                Array.Reverse(route);
                Assert.IsFalse(CompanyDirectory.MatchesRoute(receipt, profile, route));

                var legacy = DeliveryReceipt.Find(ledger.Read(), id);
                Assert.IsEmpty(legacy.Visits);
                Assert.AreEqual(receipt.Payment, legacy.Payment);
                Assert.IsFalse(CompanyDirectory.MatchesRoute(legacy, Guid.Empty, Array.Empty<string>()));
            }
            finally
            {
                root.Delete(true);
            }
        }
    }
}
