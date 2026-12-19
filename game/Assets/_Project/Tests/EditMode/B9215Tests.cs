using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CragTourMargin;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional contract and transactions.
    public class B9215Tests
    {
        [Test]
        public void SettlesPaidFreightAndRoundsEachPurchase()
        {
            var rows = new[] {
                new Entry("A", Kind.Freight, 1440, 1000),
                new Entry("a", Kind.Freight, 2879, 200),
                new Entry("pending", Kind.Freight, null, 700),
                new Entry("road", Kind.Toll, 1500, 80),
                new Entry("pump1", Kind.Fuel, 1501, 1001),
                new Entry("pump2", Kind.Fuel, 1501, 1)
            };
            var snapshot = (Entry[])rows.Clone();
            var result = Calculate(Pallets | Refrigeration, 1, 500, rows);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            var report = result.Plan.Value;
            Assert.AreEqual(1200L, report.RevenueGr);
            Assert.AreEqual(80L, report.TollsGr);
            Assert.AreEqual(502L, report.FuelGr);
            Assert.AreEqual(618L, report.MarginGr);
            Assert.AreEqual(report, Calculate(Pallets | Refrigeration, 1, 500, rows).Plan.Value);
            CollectionAssert.AreEqual(snapshot, rows);
        }

        [Test]
        public void MidnightBelongsOnlyToNextDay()
        {
            var rows = new[] {
                new Entry("old", Kind.Toll, 1439, 2),
                new Entry("paid", Kind.Freight, 2880, 900),
                new Entry("toll", Kind.Toll, 2880, 20),
                new Entry("fuel", Kind.Fuel, 2880, 1000)
            };
            var today = Calculate(Pallets, 1, 499, rows).Plan.Value;
            Assert.AreEqual(0L, today.RevenueGr);
            Assert.AreEqual(0L, today.MarginGr);
            Assert.AreEqual(381L, Calculate(Pallets, 2, 499, rows).Plan.Value.MarginGr);
        }

        [Test]
        public void LossAndSubHalfGroszAreValid()
        {
            var rows = new[] {
                new Entry("road", Kind.Toll, 0, 8),
                new Entry("fuel", Kind.Fuel, 0, 1)
            };
            var report = Calculate(Pallets, 0, 499, rows).Plan.Value;
            Assert.AreEqual(0L, report.FuelGr);
            Assert.AreEqual(-8L, report.MarginGr);
        }

        [Test]
        public void ChecksPalletsBeforeLedger()
        {
            var unknown = Calculate(null, -1, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsFalse(unknown.Plan.HasValue);
            var blocked = Calculate(LooseBulk, -1, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.IsFalse(blocked.Plan.HasValue);
        }

        [Test]
        public void RejectsInvalidScenarioAndEntriesEvenOutsideDay()
        {
            var empty = Array.Empty<Entry>();
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, 0, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, -1, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, long.MaxValue, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, 0, empty));
            var row = new Entry("x", Kind.Freight, 1440, 1);
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, 1, new[] { row, row }));
            foreach (var bad in new[] {
                new Entry(" ", Kind.Toll, 0, 1),
                new Entry("x", Kind.Fuel, null, 1),
                new Entry("x", Kind.Toll, -1, 1),
                new Entry("x", Kind.Freight, 0, -1),
                new Entry("x", Kind.Fuel, 0, 0),
                new Entry("x", (Kind)(-1), 0, 1)
            })
                Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, 1, new[] { bad }));
        }

        [Test]
        public void ChecksTotalsWithoutOverflowingIntermediateProduct()
        {
            var max = new Entry("f", Kind.Fuel, 0, long.MaxValue);
            var one = new Entry("t", Kind.Toll, 0, 2);
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, 0, 1000, new[] { max }).Plan.Value.FuelGr);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, 1001, new[] { max }));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, 1000, new[] { max, one }));
            var toll = new Entry("b", Kind.Toll, 0, long.MaxValue);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, 1, new[] { toll, one }));
        }
    }
}
