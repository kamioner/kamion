using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VolleyballNightLedger;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament, amounts in grosze.
    public class B9815Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Halls = { "a", "Z" };

        private static void CheckRow(Row row, long day, string hall, int count,
            long revenue, long cost, long balance)
        {
            Assert.AreEqual(day, row.Day);
            Assert.AreEqual(hall, row.HallId);
            Assert.AreEqual(count, row.Count);
            Assert.AreEqual(revenue, row.RevenueGr);
            Assert.AreEqual(cost, row.CostGr);
            Assert.AreEqual(balance, row.BalanceGr);
        }

        [Test]
        public void GroupsByHallInOrdinalOrderAndSkipsUnpaidCosts()
        {
            var result = Calculate(Pallets, Halls, new[]
            {
                new Trip("t", "a", 30, 200, 300),
                new Trip("T", "Z", 30, 500, 60),
                new Trip("u", "Z", null, 700, 400),
                new Trip("v", "Z", 90, 800, 140)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Rows.Count);
            CheckRow(result.Rows[0], 0, "Z", 2, 1300, 200, 1100);
            CheckRow(result.Rows[1], 0, "a", 1, 200, 300, -100);
        }

        [Test]
        public void MidnightBelongsToNextDay()
        {
            var rows = Calculate(Pallets, Halls, new[]
            {
                new Trip("x", "a", 1439, 100, 40),
                new Trip("y", "a", 1440, 300, 70)
            }).Rows;
            Assert.AreEqual(2, rows.Count);
            CheckRow(rows[0], 0, "a", 1, 100, 40, 60);
            CheckRow(rows[1], 1, "a", 1, 300, 70, 230);
        }

        [Test]
        public void ChecksPalletsBeforeScenario()
        {
            var unknown = Calculate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Rows);
            var blocked = Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Rows);
        }

        [Test]
        public void RejectsInvalidScenario()
        {
            var x = new Trip("x", "a", 0, 1, 0);
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, new[] { x }));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, Halls, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { "a", "a" }, new[] { x }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { " " }, new Trip[0]));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Halls, new[] { x, x }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Halls, new[] { new Trip("", "a", 0, 0, 0) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Halls, new[] { new Trip("x", "A", 0, 0, 0) }));
            foreach (var bad in new[] { new Trip("x", "a", -1, 0, 0),
                new Trip("x", "a", 0, -1, 0), new Trip("x", "a", 0, 0, -1) })
                Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Halls, new[] { bad }));
        }

        [Test]
        public void ChecksBothTotals()
        {
            var x = new Trip("x", "a", 0, 1, 1);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, Halls,
                new[] { x, new Trip("y", "a", 0, long.MaxValue, 0) }));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, Halls,
                new[] { x, new Trip("y", "a", 0, 0, long.MaxValue) }));
        }

        [Test]
        public void RepeatsWithoutChangingInputs()
        {
            var trips = new[] { new Trip("z", "a", null, 5, 6), new Trip("a", "Z", 0, 10, 4) };
            var copy = (Trip[])trips.Clone();
            var first = Calculate(Pallets, Halls, trips);
            var second = Calculate(Pallets, Halls, trips);
            CollectionAssert.AreEqual(first.Rows, second.Rows);
            CollectionAssert.AreEqual(copy, trips);
            CollectionAssert.AreEqual(new[] { "a", "Z" }, Halls);
            Assert.AreEqual(1, first.Rows.Count);
            CheckRow(first.Rows[0], 0, "Z", 1, 10, 4, 6);
        }
    }
}
