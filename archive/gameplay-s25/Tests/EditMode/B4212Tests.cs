using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ApiaryReceipt;

namespace Game.Tests
{
    // B-4212. Sample shipments and receipts are WORKING_VALUE.
    public sealed class B4212Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CargoFitStopsBeforeValidation()
        {
            Assert.AreEqual(Status.Unknown, Reconcile(null, null, null).State);
            Assert.AreEqual(Status.Unknown, Reconcile((CargoFit.Feature)8, null, null).State);
            var blocked = Reconcile(CargoFit.Feature.None, null, null);
            Assert.AreEqual(Status.Incompatible, blocked.State);
            Assert.AreEqual(0, blocked.Rows.Count);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, null, null).State);
        }

        [Test]
        public void PartialReceiptKeepsUntouchedSkuAndCountsEachIdOnce()
        {
            var manifest = new[] { new Shipment("a", 9), new Shipment("Z", 12) };
            var events = new[] { new Receipt("r", "Z", 4, 1), new Receipt("R", "Z", 2, 2),
                new Receipt("r", "Z", 4, 1) };
            var result = Reconcile(Pallets | CargoFit.Feature.Refrigeration, manifest, events);
            Assert.AreEqual(Status.Reconciled, result.State);
            Assert.AreEqual(2, result.Rows.Count);
            var z = result.Rows[0];
            Assert.AreEqual("Z", z.Sku);
            Assert.AreEqual(12L, z.Sent);
            Assert.AreEqual(6L, z.Accepted);
            Assert.AreEqual(3L, z.Returned);
            Assert.AreEqual(3L, z.Outstanding);
            Assert.AreEqual("a", result.Rows[1].Sku);
            Assert.AreEqual(9L, result.Rows[1].Outstanding);
            Assert.AreEqual("a", manifest[0].Sku);
            Assert.AreEqual("r", events[0].Id);
        }

        [Test]
        public void EmptyReceiptListLeavesAllSentOutstanding()
        {
            var result = Reconcile(Pallets, new[] { new Shipment("A", 7) }, new Receipt[0]);
            Assert.AreEqual(Status.Reconciled, result.State);
            Assert.AreEqual(7L, result.Rows[0].Outstanding);
        }

        [Test]
        public void OtherSkuCannotCoverExcessReturns()
        {
            var result = Reconcile(Pallets, new[] { new Shipment("A", 5), new Shipment("B", 8) },
                new[] { new Receipt("1", "A", 4, 0), new Receipt("2", "A", 0, 2) });
            Assert.AreEqual(Status.Overconfirmed, result.State);
            Assert.AreEqual(0, result.Rows.Count);
        }

        [Test]
        public void SameIdMustMatchEveryFieldEvenWhenAlreadyOverconfirmed()
        {
            var manifest = new[] { new Shipment("A", 1), new Shipment("B", 2) };
            var first = new Receipt("r", "A", 2, 0);
            foreach (var other in new[] { new Receipt("r", "B", 2, 0),
                new Receipt("r", "A", 1, 0), new Receipt("r", "A", 2, 1) })
            {
                var result = Reconcile(Pallets, manifest, new[] { first, other });
                Assert.AreEqual(Status.InvalidData, result.State);
                Assert.AreEqual(0, result.Rows.Count);
            }
        }

        [Test]
        public void RejectsInvalidDefinitionsAndMissingLists()
        {
            var empty = new Receipt[0];
            var a = new Shipment("A", 1);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, null, empty).State);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, new Shipment[0], empty).State);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, new[] { a }, null).State);
            foreach (var bad in new[] { a, new Shipment(" ", 1), new Shipment("B", 0),
                new Shipment("B", -1), default(Shipment) })
                Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, new[] { a, bad }, empty).State);
        }

        [Test]
        public void RejectsInvalidReceiptFields()
        {
            var manifest = new[] { new Shipment("A", 4) };
            foreach (var bad in new[] { new Receipt("", "A", 1, 0), new Receipt("r", " ", 0, 1),
                new Receipt("r", "a", 1, 0), new Receipt("r", "A", -1, 1),
                new Receipt("r", "A", 1, -1), new Receipt("r", "A", 0, 0), default(Receipt) })
                Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, manifest, new[] { bad }).State);
        }

        [Test]
        public void ExactLimitAndExcessCannotWrap()
        {
            var manifest = new[] { new Shipment("A", long.MaxValue) };
            var full = new Receipt("1", "A", long.MaxValue - 1, 1);
            var result = Reconcile(Pallets, manifest, new[] { full, full });
            Assert.AreEqual(Status.Reconciled, result.State);
            Assert.AreEqual(0L, result.Rows[0].Outstanding);
            var extra = new Receipt("2", "A", 2, 0);
            Assert.AreEqual(Status.Overconfirmed, Reconcile(Pallets, manifest, new[] { full, extra }).State);
            var excess = new Receipt("3", "A", long.MaxValue, 1);
            Assert.AreEqual(Status.Overconfirmed, Reconcile(Pallets, manifest, new[] { excess }).State);
        }
    }
}
