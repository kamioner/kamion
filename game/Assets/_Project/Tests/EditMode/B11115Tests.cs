using System;
using Game.Gameplay;
using NUnit.Framework;
using Ledger = Game.Gameplay.DartsMidnightLedger;
using Trip = Game.Gameplay.DartsMidnightLedger.Trip;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament data, PLN in grosze.
    public class B11115Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Halls = { "a", "Z" };

        private static void CheckRow(Ledger.Row row, long day, string hall, int count,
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
        public void GroupsPaidTripsAndOrdersHallsOrdinally()
        {
            var trips = new[] {
                new Trip("1", "a", 50, 3000, 100, 2),
                new Trip("2", "Z", 50, 400, 50, 1),
                new Trip("3", "a", null, 9000, 800, 5),
                new Trip("4", "a", 90, 2000, 300, 1)
            };
            var result = Ledger.Calculate(Pallets, Halls, trips, 600);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Rows.Count);
            CheckRow(result.Rows[0], 0, "Z", 1, 400, 650, -250);
            CheckRow(result.Rows[1], 0, "a", 2, 5000, 2200, 2800);
        }

        [Test]
        public void MidnightStartsNextDay()
        {
            var trips = new[] {
                new Trip("x", "a", 1439, 100, 10, 0),
                new Trip("y", "a", 1440, 200, 15, 0)
            };
            var rows = Ledger.Calculate(Pallets, Halls, trips, 600).Rows;
            Assert.AreEqual(2, rows.Count);
            CheckRow(rows[0], 0, "a", 1, 100, 10, 90);
            CheckRow(rows[1], 1, "a", 1, 200, 15, 185);
        }

        [Test]
        public void UnpaidOnlyCreatesNoRow()
        {
            var trips = new[] { new Trip("x", "a", null, 100, 10, 2) };
            Assert.AreEqual(0, Ledger.Calculate(Pallets, Halls, trips, 600).Rows.Count);
        }

        [Test]
        public void CargoFitStopsBeforeReadingInput()
        {
            var unknown = Ledger.Calculate(null, null, null, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Rows);
            var rejected = Ledger.Calculate(CargoFit.Feature.None, null, null, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Rows);
        }

        [Test]
        public void RejectsInvalidInput()
        {
            var x = new Trip("x", "a", 0, 1, 0, 1);
            Assert.Throws<ArgumentNullException>(() => Ledger.Calculate(Pallets, Halls, null, 1));
            Assert.Throws<ArgumentException>(() => Ledger.Calculate(Pallets, new[] { "a", "a" }, new[] { x }, 1));
            Assert.Throws<ArgumentException>(() => Ledger.Calculate(Pallets, new[] { "A" }, new[] { x }, 1));
            Assert.Throws<ArgumentException>(() => Ledger.Calculate(Pallets, Halls, new[] { x, x }, 1));
            Assert.Throws<ArgumentException>(() => Ledger.Calculate(Pallets, Halls, new[] { default(Trip) }, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Ledger.Calculate(Pallets, Halls, new[] { x }, -1));
            foreach (var bad in new[] {
                new Trip("y", "a", -1, 0, 0, 0), new Trip("y", "a", 0, -1, 0, 0),
                new Trip("y", "a", 0, 0, -1, 0), new Trip("y", "a", 0, 0, 0, -1)
            })
                Assert.Throws<ArgumentOutOfRangeException>(() => Ledger.Calculate(Pallets, Halls, new[] { bad }, 1));
        }

        [Test]
        public void RejectsOverflow()
        {
            var x = new Trip("x", "a", 0, 1, 1, 2);
            var y = new Trip("y", "a", 1, long.MaxValue, 0, 0);
            var z = new Trip("z", "a", 1, 0, long.MaxValue, 0);
            Assert.Throws<OverflowException>(() => Ledger.Calculate(Pallets, Halls, new[] { x }, long.MaxValue));
            Assert.Throws<OverflowException>(() => Ledger.Calculate(Pallets, Halls, new[] { x, y }, 1));
            Assert.Throws<OverflowException>(() => Ledger.Calculate(Pallets, Halls, new[] { x, z }, 1));
        }

        [Test]
        public void RepeatsWithoutReorderingInputAndUsesConfiguredPrice()
        {
            var trips = new[] {
                new Trip("b", "a", 2880, 900, 0, 1),
                new Trip("a", "Z", 0, 100, 0, 0)
            };
            var snapshot = (Trip[])trips.Clone();
            var first = Ledger.Calculate(Pallets, Halls, trips, 500);
            var second = Ledger.Calculate(Pallets, Halls, trips, 500);
            CollectionAssert.AreEqual(first.Rows, second.Rows);
            CollectionAssert.AreEqual(snapshot, trips);
            CollectionAssert.AreEqual(new[] { "a", "Z" }, Halls);
            CheckRow(first.Rows[1], 2, "a", 1, 900, 500, 400);
            Assert.AreEqual(300L, Ledger.Calculate(Pallets, Halls, trips, 600).Rows[1].BalanceGr);
        }
    }
}
