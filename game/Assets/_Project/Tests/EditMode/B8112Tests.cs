using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardStakePairs;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample contract quantities, in pieces.
    public sealed class B8112Tests
    {
        static readonly Plot A = new Plot("A", 2, 3);
        static readonly Stock Full = new Stock("A", 3, 6, 9);

        static void Check(Balance row, string id, long kits, long trees, long stakes, long ties)
        {
            Assert.AreEqual(id, row.Remaining.PlotId);
            Assert.AreEqual(kits, row.Kits);
            Assert.AreEqual(trees, row.Remaining.Trees);
            Assert.AreEqual(stakes, row.Remaining.Stakes);
            Assert.AreEqual(ties, row.Remaining.Ties);
        }

        [Test]
        public void ExactAndPartial()
        {
            var result = Calculate(F.Pallets | F.Refrigeration, new[] { A }, new[] { Full });
            Assert.AreEqual(V.Compatible, result.Status);
            Check(result.Results[0], "A", 3, 0, 0, 0);
            Check(Calculate(F.Pallets, new[] { A }, new[] { new Stock("A", 6, 7, 11) })
                .Results[0], "A", 3, 3, 1, 2);
        }

        [Test]
        public void SurplusStaysLocalAndSnapshotsAreRepeatable()
        {
            var plots = new[] { new Plot("a", 1, 2), A };
            var stocks = new[] { new Stock("A", 4, 1, 15), new Stock("a", 2, 10, 4) };
            var before = (Stock[])stocks.Clone();
            var definitions = (Plot[])plots.Clone();
            for (int i = 0; i < 2; i++)
            {
                var rows = Calculate(F.Pallets, plots, stocks).Results;
                Assert.AreEqual(2, rows.Count);
                Check(rows[0], "a", 2, 0, 8, 0);
                Check(rows[1], "A", 0, 4, 1, 15);
                Assert.AreEqual(before, stocks);
                Assert.AreEqual(definitions, plots);
            }
        }

        [Test]
        public void EmptyAndLimitingResources()
        {
            Check(Calculate(F.Pallets, new[] { A }, Array.Empty<Stock>()).Results[0],
                "A", 0, 0, 0, 0);
            Check(Calculate(F.Pallets, new[] { A }, new[] { new Stock("A", 1, 9, 9) })
                .Results[0], "A", 1, 0, 7, 6);
            Check(Calculate(F.Pallets, new[] { A }, new[] { new Stock("A", 5, 12, 5) })
                .Results[0], "A", 1, 4, 10, 2);
        }

        [Test]
        public void MaximumCounts()
        {
            const long m = long.MaxValue;
            var rows = Calculate(F.Pallets, new[] { new Plot("B", m, 1), new Plot("C", 1, 1) },
                new[] { new Stock("B", m, m, m), new Stock("C", m, m, m) }).Results;
            Check(rows[0], "B", 1, m - 1, 0, m - 1);
            Check(rows[1], "C", m, 0, 0, 0);
        }

        [Test]
        public void CargoFirst()
        {
            foreach (var feature in new F?[] { null, (F)8, F.None, F.LooseBulk })
            {
                var result = Calculate(feature, null, null);
                Assert.AreEqual(feature == null || feature == (F)8 ? V.Unknown : V.Incompatible,
                    result.Status);
                Assert.IsNull(result.Results);
            }
        }

        [Test]
        public void InvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Calculate(F.Pallets, null, new[] { Full }));
            Assert.Throws<ArgumentException>(() => Calculate(F.Pallets, new[] { A, A }, new[] { Full }));
            foreach (var plot in new[] { new Plot(" ", 1, 1), new Plot("A", 0, 1),
                new Plot("A", 1, 0), new Plot("A", -1, 1), new Plot("A", 1, -1) })
                Assert.Throws<ArgumentException>(() => Calculate(F.Pallets, new[] { plot }, Array.Empty<Stock>()));
        }

        [Test]
        public void InvalidSnapshots()
        {
            Assert.Throws<ArgumentNullException>(() => Calculate(F.Pallets, new[] { A }, null));
            Assert.Throws<ArgumentException>(() => Calculate(F.Pallets, new[] { A }, new[] { Full, Full }));
            foreach (var stock in new[] { new Stock(null, 0, 0, 0), new Stock("a", 1, 1, 1),
                new Stock("A", -1, 0, 0), new Stock("A", 0, -1, 0), new Stock("A", 0, 0, -1) })
                Assert.Throws<ArgumentException>(() => Calculate(F.Pallets, new[] { A }, new[] { stock }));
        }
    }
}
