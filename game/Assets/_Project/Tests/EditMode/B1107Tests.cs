using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1107Tests
    {
        // WORKING_VALUE: synthetic receipts and page capacities.
        [Test]
        public void RestoredReceiptFollowsCapacityAndProfile()
        {
            var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            try
            {
                var ledger = new DeliveryLedger(Path.Combine(root.FullName, "ledger"));
                var profile = Guid.NewGuid();
                var route = new[] { new DeliveryReceipt.Visit("region", "test") };
                var rows = new DeliveryReceipt[6];
                for (int i = 0; i < rows.Length; i++)
                {
                    var id = ledger.Accept("test", 0m);
                    rows[i] = DeliveryReceipt.Find(ledger.Read(), id).WithRoute(profile, route);
                }

                var selection = new ReceiptSelection();
                AssertEmpty(ReceiptPage.FromIndex(selection.RestoreIndex(rows), 5));
                selection.Select(rows[5]);
                var first = ReceiptPage.FromIndex(selection.RestoreIndex(rows), 5);
                Assert.AreEqual(1, first.PageIndex);
                Assert.AreEqual(0, first.Position);
                var resized = ReceiptPage.FromIndex(selection.RestoreIndex(rows), 6);
                Assert.AreEqual(0, resized.PageIndex);
                Assert.AreEqual(5, resized.Position);

                var filtered = new ArraySegment<DeliveryReceipt>(rows, 0, 5);
                AssertEmpty(ReceiptPage.FromIndex(selection.RestoreIndex(filtered), 5));
                selection.Select(rows[5]);
                var foreign = DeliveryReceipt.Find(ledger.Read(), rows[5].DeliveryId)
                    .WithRoute(Guid.NewGuid(), route);
                AssertEmpty(ReceiptPage.FromIndex(selection.RestoreIndex(new[] { foreign }), 5));
            }
            finally
            {
                root.Delete(true);
            }
        }

        static void AssertEmpty(ReceiptPage target)
        {
            Assert.IsNull(target.PageIndex);
            Assert.IsNull(target.Position);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void InvalidCapacityThrowsEvenWithoutSelection(int capacity)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ReceiptPage.FromIndex(-1, capacity));
        }
    }
}
