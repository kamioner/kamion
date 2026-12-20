using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.SquashMidnightLedger;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament trips, minutes and grosz amounts.
    public class B10615Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Clubs = { "a", "Z" };

        private static void CheckRow(Row row, long day, string club, int count,
            long revenue, long cost, long balance)
        {
            Assert.AreEqual(day, row.Day);
            Assert.AreEqual(club, row.ClubId);
            Assert.AreEqual(count, row.Count);
            Assert.AreEqual(revenue, row.RevenueGr);
            Assert.AreEqual(cost, row.CostGr);
            Assert.AreEqual(balance, row.BalanceGr);
        }

        [Test]
        public void GroupsPaidTripsAndLeavesInputUntouched()
        {
            var trips = new[]
            {
                new Trip("t1", "a", 15, 100, 160),
                new Trip("t2", "Z", 15, 800, 200),
                new Trip("t3", "Z", null, 999, 888),
                new Trip("t4", "Z", 20, 350, 50)
            };
            var snapshot = (Trip[])trips.Clone();
            var report = Build(Pallets, Clubs, trips);
            Assert.AreEqual(CargoFit.Verdict.Compatible, report.Status);
            Assert.AreEqual(2, report.Rows.Count);
            CheckRow(report.Rows[0], 0, "Z", 2, 1150, 250, 900);
            CheckRow(report.Rows[1], 0, "a", 1, 100, 160, -60);
            Assert.AreEqual(report.Rows, Build(Pallets, Clubs, trips).Rows);
            Assert.AreEqual(snapshot, trips);
            Assert.AreEqual(new[] { "a", "Z" }, Clubs);
        }

        [Test]
        public void MidnightStartsNextDay()
        {
            var rows = Build(Pallets, Clubs, new[]
            {
                new Trip("x", "a", 1439, 20, 3),
                new Trip("y", "a", 1440, 50, 8),
                new Trip("z", "a", 2879, 11, 1)
            }).Rows;
            Assert.AreEqual(2, rows.Count);
            CheckRow(rows[0], 0, "a", 1, 20, 3, 17);
            CheckRow(rows[1], 1, "a", 2, 61, 9, 52);
        }

        [Test]
        public void UnpaidOnlyReturnsEmptyReport()
        {
            Assert.AreEqual(0, Build(Pallets, Clubs, new[] { new Trip("x", "a", null, 2, 1) }).Rows.Count);
        }

        [Test]
        public void FitBlocksBeforeValidation()
        {
            var unknown = Build(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Rows);
            var blocked = Build(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Rows);
        }

        [Test]
        public void RejectsInvalidReferencesAndIds()
        {
            var x = new Trip("x", "a", 0, 1, 1);
            Assert.Throws<ArgumentNullException>(() => Build(Pallets, Clubs, null));
            Assert.Throws<ArgumentException>(() => Build(Pallets, new[] { "a", "a" }, new[] { x }));
            Assert.Throws<ArgumentException>(() => Build(Pallets, Clubs, new[] { x, x }));
            Assert.Throws<ArgumentException>(() => Build(Pallets, Clubs, new[] { new Trip(" ", "a", 0, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Build(Pallets, Clubs, new[] { new Trip("x", "A", 0, 1, 1) }));
        }

        [Test]
        public void RejectsNegativeValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Build(Pallets, Clubs, new[] { new Trip("x", "a", -1, 1, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build(Pallets, Clubs, new[] { new Trip("x", "a", 0, -1, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build(Pallets, Clubs, new[] { new Trip("x", "a", 0, 1, -1) }));
        }

        [Test]
        public void ChecksBothTotals()
        {
            var max = new Trip("x", "a", 0, long.MaxValue, long.MaxValue);
            Assert.Throws<OverflowException>(() => Build(Pallets, Clubs, new[] { max, new Trip("y", "a", 1, 1, 0) }));
            Assert.Throws<OverflowException>(() => Build(Pallets, Clubs, new[] { max, new Trip("y", "a", 1, 0, 1) }));
        }
    }
}
