using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic readings, IDs, seconds and litres. Price comes from D102 data.
    public sealed class Wave29B829Tests
    {
        [Test]
        public void CouplingInsideSampleLeavesOnlyThatIntervalUnresolvedWithoutRebilling()
        {
            var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                var settings = EconomySettings.Load(Path.Combine(directory, "EconomySettings.json"));
                var ledger = new FuelLedger(directory, settings);
                var a = Guid.NewGuid();
                var b = Guid.NewGuid();
                ledger.Purchase(Guid.NewGuid(), a, 10, 50, 0, 2);
                ledger.Purchase(Guid.NewGuid(), Guid.NewGuid(), 15, 50, 0, 4);
                ledger.Purchase(Guid.NewGuid(), b, 20, 50, 0, 3);
                var snapshot = ledger.Read();
                var baseline = new FuelAttributionTrace(snapshot, a, b, 10, 20);
                Assert.IsNull(baseline.UnresolvedKm);
                Assert.AreEqual(9 * settings.FuelPricePerLitre, snapshot.TotalCost);

                foreach (bool inside in new[] { false, true })
                {
                    var mileage = new EmptyMileage();
                    mileage.Record(100, false);
                    mileage.Record(102, false);
                    mileage.Record(106, true, changedBetweenReadings: inside);
                    mileage.Record(109, true);
                    var trace = new FuelAttributionTrace(snapshot, a, b, 10, 20, mileage);
                    mileage.Record(110, true); // Trace must retain its snapshot.
                    TestContext.WriteLine($"WORKING_VALUE inside={inside} empty={trace.EmptyKm} assigned={trace.AssignedKm} unresolved={trace.UnresolvedKm} km A={trace.CostA} B={trace.CostB} outside={trace.CostOutsidePair} total={trace.TotalCost} ledger={trace.LedgerCost} delta={trace.CostDifference} {settings.Currency}");
                    Assert.AreEqual(inside ? 2d : 6d, trace.EmptyKm);
                    Assert.AreEqual(3d, trace.AssignedKm);
                    Assert.AreEqual(inside ? 4d : 0d, trace.UnresolvedKm);
                    Assert.AreEqual(109d - 100, trace.EmptyKm + trace.AssignedKm + trace.UnresolvedKm);
                    Assert.AreEqual(baseline.CostA, trace.CostA);
                    Assert.AreEqual(baseline.CostB, trace.CostB);
                    Assert.AreEqual(baseline.CostOutsidePair, trace.CostOutsidePair);
                    Assert.AreEqual(snapshot.TotalCost, trace.TotalCost);
                    Assert.AreEqual(0m, trace.CostDifference);
                }
                Assert.AreEqual(snapshot.TotalCost, ledger.Read().TotalCost);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }
    }
}
