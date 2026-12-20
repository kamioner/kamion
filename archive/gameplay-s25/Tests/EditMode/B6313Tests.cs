using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FoldCrateDeposit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate numbers, customers and amounts in grosze.
    public class B6313Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesOriginalAmountsOnceAndPreservesScanOrder()
        {
            var entries = new[] {
                new Deposit("A", "K", 101, true), new Deposit("a", "K", 250, true),
                new Deposit("B", "K", 400, false), new Deposit("C", "k", 700, true),
                new Deposit("D", "K", 600, true)
            };
            var scans = new[] { "a", "B", "a", "C", "X", "A" };
            var before = (Deposit[])entries.Clone();
            var first = Propose(Pallets | CargoFit.Feature.LooseBulk, "K", entries, scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            var result = first.Result;
            Assert.AreEqual(351L, result.TotalGrosze);
            CollectionAssert.AreEqual(new[] { before[1], before[0] }, result.Refunds);
            CollectionAssert.AreEqual(new[] {
                ("B", Skip.Closed), ("a", Skip.Rescan), ("C", Skip.OtherCustomer), ("X", Skip.UnknownNumber)
            }, result.Skipped);

            var again = Propose(Pallets | CargoFit.Feature.LooseBulk, "K", entries, scans).Result;
            Assert.AreEqual(result.TotalGrosze, again.TotalGrosze);
            CollectionAssert.AreEqual(result.Refunds, again.Refunds);
            CollectionAssert.AreEqual(result.Skipped, again.Skipped);
            CollectionAssert.AreEqual(before, entries);
            CollectionAssert.AreEqual(new[] { "a", "B", "a", "C", "X", "A" }, scans);
        }

        [Test]
        public void AllSkippedStillExplainsEachScan()
        {
            var result = Propose(Pallets, "K", Array.Empty<Deposit>(), new[] { "X", "X" }).Result;
            Assert.AreEqual(0L, result.TotalGrosze);
            Assert.AreEqual(0, result.Refunds.Count);
            CollectionAssert.AreEqual(new[] { ("X", Skip.UnknownNumber), ("X", Skip.Rescan) }, result.Skipped);
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None, CargoFit.Feature.Refrigeration })
            {
                var response = Propose(feature, "K", null, null);
                Assert.AreEqual(feature == null || feature == (CargoFit.Feature)8
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible, response.Status);
                Assert.IsNull(response.Result);
            }
        }

        [Test]
        public void RejectsInvalidSnapshotEvenWithoutScans()
        {
            var empty = Array.Empty<string>();
            var valid = new Deposit("A", "K", 1, true);
            Assert.Throws<ArgumentNullException>(() => Propose(Pallets, "K", null, empty));
            Assert.Throws<ArgumentNullException>(() => Propose(Pallets, "K", new[] { valid }, null));
            Assert.Throws<ArgumentException>(() => Propose(Pallets, " ", new[] { valid }, empty));
            Assert.Throws<ArgumentException>(() => Propose(Pallets, "K", new[] { valid }, new[] { "A " }));
            Assert.Throws<ArgumentException>(() => Propose(Pallets, "K", new[] { valid, valid }, empty));
            Assert.Throws<ArgumentException>(() => Propose(Pallets, "K", new[] { default(Deposit) }, empty));
            Assert.Throws<ArgumentException>(() => Propose(Pallets, "K", new[] { new Deposit("A", "", 1, false) }, empty));
            foreach (long amount in new long[] { 0, -1 })
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    Propose(Pallets, "K", new[] { new Deposit("A", "K", amount, false) }, empty));
        }

        [Test]
        public void ChecksOverflowOnlyForEligibleUniqueNumbers()
        {
            var entries = new[] { new Deposit("A", "K", long.MaxValue, true), new Deposit("B", "K", 1, true) };
            Assert.AreEqual(long.MaxValue, Propose(Pallets, "K", entries, new[] { "A", "A" }).Result.TotalGrosze);
            Assert.Throws<OverflowException>(() => Propose(Pallets, "K", entries, new[] { "A", "B" }));
        }
    }
}
