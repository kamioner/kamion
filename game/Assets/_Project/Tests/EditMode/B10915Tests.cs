using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BrassMidnightLedger;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — fikcyjne kursy przeglądu.
    public sealed class B10915Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private readonly string[] centres = { "a", "Z" };

        private static void CheckRow(Row row, long day, string centre, int count,
            long revenue, long cost, long balance)
        {
            Assert.AreEqual((day, centre, count, revenue, cost, balance),
                (row.Day, row.CultureCentreId, row.Count, row.RevenueGrosz, row.CostGrosz, row.BalanceGrosz));
        }

        [Test]
        public void GroupsByDayThenOrdinalCentreAndLeavesInputsIntact()
        {
            var trips = new[]
            {
                new Trip("4", "Z", 1500, 100, 25),
                new Trip("3", "a", 70, 900, 110),
                new Trip("1", "Z", 0, 200, 300),
                new Trip("2", "a", null, 800, 700),
                new Trip("5", "a", 60, 350, 60)
            };
            var original = (Trip[])trips.Clone();
            var result = Calculate(Pallets, centres, trips);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(3, result.Rows.Count);
            CheckRow(result.Rows[0], 0, "Z", 1, 200, 300, -100);
            CheckRow(result.Rows[1], 0, "a", 2, 1250, 170, 1080);
            CheckRow(result.Rows[2], 1, "Z", 1, 100, 25, 75);
            CollectionAssert.AreEqual(result.Rows, Calculate(Pallets, centres, trips).Rows);
            CollectionAssert.AreEqual(original, trips);
            CollectionAssert.AreEqual(new[] { "a", "Z" }, centres);
        }

        [Test]
        public void MidnightStartsNextDay()
        {
            var rows = Calculate(Pallets, centres, new[]
            {
                new Trip("1", "a", 1439, 10, 3),
                new Trip("2", "a", 1440, 20, 4),
                new Trip("3", "a", 2879, 30, 5),
                new Trip("4", "a", 2880, 40, 6)
            }).Rows;
            Assert.AreEqual(3, rows.Count);
            CheckRow(rows[0], 0, "a", 1, 10, 3, 7);
            CheckRow(rows[1], 1, "a", 2, 50, 9, 41);
            CheckRow(rows[2], 2, "a", 1, 40, 6, 34);
        }

        [Test]
        public void UnpaidCreatesNoRow()
        {
            Assert.AreEqual(0, Calculate(Pallets, centres, new[] { new Trip("1", "a", null, 1, 2) }).Rows.Count);
            Assert.AreEqual(0, Calculate(Pallets, centres, Array.Empty<Trip>()).Rows.Count);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Calculate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Rows);
            var blocked = Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Rows);
        }

        [Test]
        public void RejectsInvalidIdentifiersAndReferences()
        {
            var trip = new Trip("1", "a", 1, 1, 1);
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, new[] { trip }));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, centres, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { "a", "a" }, new[] { trip }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { " " }, Array.Empty<Trip>()));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, centres, new[] { trip, trip }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, centres, new[] { new Trip("", "a", 0, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, centres, new[] { new Trip("1", "A", null, 1, 1) }));
        }

        [Test]
        public void RejectsNegativeValuesAndOverflow()
        {
            void Run(long minute, long revenue, long cost) => Calculate(Pallets, centres,
                new[] { new Trip("1", "a", minute, revenue, cost), new Trip("2", "a", 0, 1, 1) });
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(-1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(0, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(0, 0, -1));
            Assert.Throws<OverflowException>(() => Run(0, long.MaxValue, 0));
            Assert.Throws<OverflowException>(() => Run(0, 0, long.MaxValue));
            var rows = Calculate(Pallets, centres, new[] { new Trip("1", "a", long.MaxValue, 0, long.MaxValue) }).Rows;
            CheckRow(rows[0], long.MaxValue / 1440, "a", 1, 0, long.MaxValue, -long.MaxValue);
        }
    }
}
