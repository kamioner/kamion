using System;
using Game.Gameplay;
using NUnit.Framework;
using Stock = Game.Gameplay.FoldCrateDemand.Stock;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: przykładowe stany filii w sztukach.
    public class B6301Tests
    {
        [Test]
        public void KeepsBranchesAndTypesSeparate()
        {
            var stocks = new[]
            {
                new Stock("B", "X", 2, 4, 3),
                new Stock("A", "Y", 1, 2, 1),
                new Stock("A", "X", 12, 4, 3)
            };
            var result = FoldCrateDemand.Calculate(stocks, Feature.Pallets | Feature.Refrigeration);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            var rows = result.Balances;
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual(("A", "X", 5L, 0L), Key(rows[0]));
            Assert.AreEqual(("A", "Y", 0L, 2L), Key(rows[1]));
            Assert.AreEqual(("B", "X", 0L, 5L), Key(rows[2]));
        }

        private static (string, string, long, long) Key(FoldCrateDemand.Balance row) =>
            (row.BranchId, row.TypeId, row.Surplus, row.Shortage);

        [Test]
        public void ReturnsBalancedRowsAndAcceptsEmptyList()
        {
            var rows = FoldCrateDemand.Calculate(new[]
            {
                new Stock("A", "X", 7, 4, 3), new Stock("B", "X", 0, 0, 0)
            }, Feature.Pallets).Balances;
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual(("A", "X", 0L, 0L), Key(rows[0]));
            Assert.AreEqual(("B", "X", 0L, 0L), Key(rows[1]));
            Assert.AreEqual(0, FoldCrateDemand.Calculate(Array.Empty<Stock>(), Feature.Pallets).Balances.Count);
        }

        [Test]
        public void RepeatsInOrdinalOrderWithoutMutatingInput()
        {
            var a = new Stock("a", "X", 1, 0, 0);
            var z = new Stock("Z", "X", 2, 0, 0);
            var input = new[] { a, z };
            var first = FoldCrateDemand.Calculate(input, Feature.Pallets).Balances;
            Assert.AreEqual(a, input[0]);
            Assert.AreEqual(z, input[1]);
            var second = FoldCrateDemand.Calculate(new[] { z, a }, Feature.Pallets).Balances;
            Assert.AreEqual("Z", first[0].BranchId);
            Assert.AreEqual(Key(first[0]), Key(second[0]));
            Assert.AreEqual(Key(first[1]), Key(second[1]));
        }

        [Test]
        public void BlocksUndeclaredUnknownAndMissingPallets()
        {
            Blocked(null, Verdict.Unknown);
            Blocked((Feature)8, Verdict.Unknown);
            Blocked(Feature.None, Verdict.Incompatible);
            Blocked(Feature.LooseBulk, Verdict.Incompatible);
        }

        private static void Blocked(Feature? declared, Verdict expected)
        {
            var result = FoldCrateDemand.Calculate(new[] { new Stock("A", "X", 5, 1, 1) }, declared);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Balances);
        }

        [Test]
        public void RejectsMissingIdsAndDuplicatePairs()
        {
            Assert.Throws<ArgumentNullException>(() => FoldCrateDemand.Calculate(null, Feature.Pallets));
            foreach (string id in new[] { null, "", " ", " A", "X\nY" })
            {
                Assert.Throws<ArgumentException>(() => Check(new Stock(id, "X", 0, 0, 0)));
                Assert.Throws<ArgumentException>(() => Check(new Stock("A", id, 0, 0, 0)));
            }
            Assert.Throws<ArgumentException>(() => Check(new Stock("A", "X", 1, 0, 0),
                new Stock("B", "X", 0, 0, 0), new Stock("A", "X", 2, 0, 0)));
        }

        private static void Check(params Stock[] rows) => FoldCrateDemand.Calculate(rows, Feature.Pallets);

        [Test]
        public void RejectsNegativeCounts()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Stock("A", "X", -1, 0, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Stock("A", "X", 0, -1, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Stock("A", "X", 0, 0, -1)));
        }

        [Test]
        public void ChecksBothSubtractionAndShortageMagnitude()
        {
            const long max = long.MaxValue;
            var rows = FoldCrateDemand.Calculate(new[]
            {
                new Stock("A", "X", max, 0, 0), new Stock("B", "X", max, max, max)
            }, Feature.Pallets).Balances;
            Assert.AreEqual(max, rows[0].Surplus);
            Assert.AreEqual(max, rows[1].Shortage);
            Assert.Throws<OverflowException>(() => Check(new Stock("A", "X", 0, max, 1)));
            Assert.Throws<OverflowException>(() => Check(new Stock("A", "X", 0, max, 2)));
        }
    }
}
