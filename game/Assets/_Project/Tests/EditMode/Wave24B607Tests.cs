using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;
using Category = Game.Gameplay.FuelAttributionTrace.Category;
using Timing = Game.Gameplay.FuelAttributionTrace.Timing;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic company, IDs, simulation seconds and volumes.
    public sealed class Wave24B607Tests
    {
        readonly Guid a = Guid.NewGuid();
        readonly Guid b = Guid.NewGuid();
        string directory;
        EconomySettings settings;
        FuelLedger ledger;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            settings = EconomySettings.Load(Path.Combine(directory, "EconomySettings.json"));
            ledger = new FuelLedger(directory, settings);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void GapAndRetryKeepOriginalAttributionAcrossReads()
        {
            var first = ledger.Purchase(Guid.NewGuid(), a, 15, 50, 0, 2);
            var second = ledger.Purchase(Guid.NewGuid(), b, 15, 50, 0, 3);
            var other = ledger.Purchase(Guid.NewGuid(), Guid.NewGuid(), 15, 50, 0, 4);
            Check(ledger.Read());
            var reopened = new FuelLedger(directory, settings);
            var retry = reopened.Purchase(first.ReceiptId, b, 21, 50, 0, 9);
            Assert.AreEqual(a, retry.DeliveryId);
            Assert.AreEqual(15, retry.SimulationSeconds);
            Assert.AreEqual(first.Cost, retry.Cost);
            Check(new FuelLedger(directory, settings).Read());

            void Check(FuelLedger.Snapshot snapshot)
            {
                var trace = new FuelAttributionTrace(snapshot, a, b, 10, 20);
                Assert.AreEqual(3, trace.Rows.Count);
                Assert.AreEqual(first.Cost, trace.CostA);
                Assert.AreEqual(second.Cost, trace.CostB);
                Assert.AreEqual(other.Cost, trace.CostOutsidePair);
                Assert.AreEqual(snapshot.TotalCost, trace.CostA + trace.CostB + trace.CostOutsidePair);
                var receipts = new[] { first, second, other };
                var categories = new[] { Category.A, Category.B, Category.OutsidePair };
                for (int i = 0; i < receipts.Length; i++)
                {
                    var row = trace.Rows[i];
                    Assert.AreEqual(receipts[i].ReceiptId, row.Receipt.ReceiptId);
                    Assert.AreEqual(receipts[i].DeliveryId, row.Receipt.DeliveryId);
                    Assert.AreEqual(categories[i], row.Attribution);
                    Assert.AreEqual(Timing.Between, row.Position);
                    TestContext.WriteLine(FormattableString.Invariant(
                        $"B607|{row.Receipt.ReceiptId}|{row.Receipt.SimulationSeconds}|{row.Receipt.DeliveryId}|{row.Attribution}|{row.Position}|{row.Receipt.Cost}"));
                }
            }
        }

        [TestCase(9, 20, Timing.BeforeEndA)]
        [TestCase(10, 20, Timing.AtEndA)]
        [TestCase(20, 20, Timing.AtStartB)]
        [TestCase(21, 20, Timing.AfterStartB)]
        [TestCase(10, 10, Timing.AtBoth)]
        public void TimeDoesNotReassign(int seconds, int startB, Timing expected)
        {
            ledger.Purchase(Guid.NewGuid(), b, seconds, 50, 0, 1);
            var row = new FuelAttributionTrace(ledger.Read(), a, b, 10, startB).Rows[0];
            Assert.AreEqual(expected, row.Position);
            Assert.AreEqual(Category.B, row.Attribution);
        }

        [Test]
        public void RejectsMissingIdsAndAmbiguousPair()
        {
            Assert.Throws<InvalidDataException>(() => ledger.Purchase(Guid.Empty, a, 15, 50, 0, 1));
            Assert.Throws<InvalidDataException>(() => ledger.Purchase(Guid.NewGuid(), Guid.Empty, 15, 50, 0, 1));
            var empty = ledger.Read();
            Assert.IsEmpty(empty.Costs);
            Assert.Throws<ArgumentException>(() => new FuelAttributionTrace(empty, a, a, 10, 20));
            Assert.Throws<ArgumentException>(() => new FuelAttributionTrace(empty, Guid.Empty, b, 10, 20));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FuelAttributionTrace(empty, a, b, 20, 10));
        }
    }
}
