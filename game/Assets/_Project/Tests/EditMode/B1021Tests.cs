using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1021Tests
    {
        // WORKING_VALUE: synthetic deliveries, opening balance and route.
        [TestCase(0, TestName = "DispatcherToWaybill")]
        [TestCase(1, TestName = "WaybillToDispatcher")]
        public void SelectionFollowsReceiptAcrossSkins(int start)
        {
            var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            try
            {
                var ledger = new DeliveryLedger(Path.Combine(root.FullName, "ledger"));
                var first = ledger.Accept("first", 0m);
                var second = ledger.Accept("second", 0m);
                var snapshot = ledger.Read();
                var profile = Guid.NewGuid();
                var route = new[] { new DeliveryReceipt.Visit("region", "test") };
                var raw = DeliveryReceipt.Find(snapshot, first);
                var a = raw.WithRoute(profile, route);
                var b = DeliveryReceipt.Find(snapshot, second).WithRoute(profile, route);
                var foreign = raw.WithRoute(Guid.NewGuid(), route);
                var original = start == 0 ? new[] { a, b } : new[] { b, a };
                var reversed = new[] { original[1], original[0] };
                var selection = new ReceiptSelection();
                selection.Select(original[start]);
                Assert.AreEqual(1 - start, selection.RestoreIndex(reversed));
                Assert.AreEqual(start, selection.RestoreIndex(original));
                Assert.AreEqual(1, selection.RestoreIndex(new[] { foreign, a }));

                foreach (var rows in new[] { new[] { b }, new[] { foreign, b }, Array.Empty<DeliveryReceipt>() })
                {
                    selection.Select(a);
                    Assert.AreEqual(-1, selection.RestoreIndex(rows));
                    Assert.AreEqual(Guid.Empty, selection.ProfileId);
                    Assert.AreEqual(Guid.Empty, selection.DeliveryId);
                    Assert.AreEqual(-1, selection.RestoreIndex(original));
                }

                selection.Select(a);
                selection.Select(raw);
                Assert.AreEqual(-1, selection.RestoreIndex(original));
            }
            finally
            {
                root.Delete(true);
            }
        }
    }
}
