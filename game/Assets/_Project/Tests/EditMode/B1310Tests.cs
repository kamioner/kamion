using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1310Tests
    {
        [Test]
        public void EmptyHistoryHasNoRows()
        {
            Assert.That(RouteRepeatDistance.Calculate(Array.Empty<Guid>(),
                new Dictionary<Guid, DeliveryLedger.Delivery>()), Is.Empty);
        }

        [Test]
        public void SettlementPreservesAcceptanceDistancesAndInputs()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                var ledger = new DeliveryLedger(path);
                var ids = new[] { "A", "B", "A", "A" }.Select(route => ledger.Accept(route, 0m)).ToArray();
                var original = ids.ToArray();
                Check(ids, original, ledger);
                Assert.That(ledger.ConfirmUnload(ids[0], 0m), Is.EqualTo(DeliveryLedger.Result.Paid));
                Check(ids, original, ledger);
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".lock");
                File.Delete(path + ".tmp");
            }
        }

        static void Check(Guid[] ids, Guid[] original, DeliveryLedger ledger)
        {
            var byId = ledger.Read().Deliveries.ToDictionary(d => d.Id);
            var before = byId.ToArray();
            var rows = RouteRepeatDistance.Calculate(ids, byId);
            Assert.That(ids, Is.EqualTo(original));
            Assert.That(byId.ToArray(), Is.EqualTo(before));
            Assert.That(rows.Select(r => r.DeliveryId), Is.EqualTo(original));
            Assert.That(rows.Select(r => r.PreviousId),
                Is.EqualTo(new Guid?[] { null, null, original[0], original[2] }));
            Assert.That(rows.Select(r => r.InterveningCount),
                Is.EqualTo(new int?[] { null, null, 1, 0 }));
        }
    }
}
