using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1013Tests
    {
        [TestCase("  ")]
        [TestCase("")]
        [TestCase(null)]
        public void KeepsLedgerOrderAndReasonsAcrossMapChanges(string blank)
        {
            // WORKING_VALUE
            var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(folder);
            try
            {
                var ledger = new DeliveryLedger(Path.Combine(folder, "ledger"));
                var first = ledger.Accept("A", 0m);
                Assert.AreEqual(DeliveryLedger.Result.Paid, ledger.ConfirmUnload(first, 0m));
                var second = ledger.Accept("A", 0m);
                var third = ledger.Accept("B", 0m);
                ledger.Accept("C", 0m);
                var snapshot = ledger.Read();
                var map = new Dictionary<string, string> { ["B"] = blank, ["C"] = "east" };

                var trips = UnassignedTrips.Find(snapshot, map);
                CollectionAssert.AreEqual(new[]
                {
                    (first, UnassignedTrips.Reason.MissingEntry),
                    (second, UnassignedTrips.Reason.MissingEntry),
                    (third, UnassignedTrips.Reason.BlankBranchId)
                }, trips);

                map["A"] = "west";
                CollectionAssert.AreEqual(new[] { (third, UnassignedTrips.Reason.BlankBranchId) },
                    UnassignedTrips.Find(snapshot, map));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }
    }
}
