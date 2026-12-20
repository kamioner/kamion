using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.IcefishMidnightLedger;

namespace Game.Tests.EditMode
{
    // Fikcyjny scenariusz WORKING_VALUE.
    public class B10815Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Stands = { "a", "Z" };

        [Test]
        public void GroupsPaidTripsAndOrdersStandsOrdinally()
        {
            var trips = new[]
            {
                new Trip("1", "a", 0, 100, 150),
                new Trip("2", "Z", 50, 400, 60),
                new Trip("3", "Z", null, 999, 999),
                new Trip("4", "Z", 55, 10, 5)
            };
            var result = Calculate(Pallets, Stands, trips);
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Rows.Count, Is.EqualTo(2));
            CheckRow(result.Rows[0], "Z", 0, 2, 410, 65, 345);
            CheckRow(result.Rows[1], "a", 0, 1, 100, 150, -50);
        }

        private static void CheckRow(Row row, string stand, long day, int count,
            long revenue, long cost, long balance)
        {
            Assert.That((row.StandId, row.Day, row.Count, row.RevenueGrosz, row.CostGrosz, row.BalanceGrosz),
                Is.EqualTo((stand, day, count, revenue, cost, balance)));
        }

        [Test]
        public void MidnightStartsNextDay()
        {
            var rows = Calculate(Pallets, Stands, new[]
            {
                new Trip("1", "a", 1439, 50, 12),
                new Trip("2", "a", 1440, 0, 7)
            }).Rows;
            Assert.That(rows.Count, Is.EqualTo(2));
            CheckRow(rows[0], "a", 0, 1, 50, 12, 38);
            CheckRow(rows[1], "a", 1, 1, 0, 7, -7);
        }

        [Test]
        public void RefusesBeforeReadingInput()
        {
            var unknown = Calculate(null, null, null);
            var incompatible = Calculate(CargoFit.Feature.None, null, null);
            Assert.That(unknown.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Rows, Is.Null);
            Assert.That(incompatible.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(incompatible.Rows, Is.Null);
        }

        [Test]
        public void RejectsInvalidInput()
        {
            var trip = new Trip("1", "a", null, 0, 0);
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, new[] { trip }));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, Stands, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { "a", "a" }, new[] { trip }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Stands, new[] { trip, trip }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Stands, new[] { new Trip(" ", "a", 1, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Stands, new[] { new Trip("1", "A", 1, 1, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Stands, new[] { new Trip("1", "a", -1, 1, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Stands, new[] { new Trip("1", "a", 1, -1, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Stands, new[] { new Trip("1", "a", 1, 1, -1) }));
        }

        [Test]
        public void DetectsOverflowInEitherTotal()
        {
            var first = new Trip("1", "a", 0, long.MaxValue, long.MaxValue);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, Stands, new[] { first, new Trip("2", "a", 1, 1, 0) }));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, Stands, new[] { first, new Trip("2", "a", 1, 0, 1) }));
        }

        [Test]
        public void RepeatableWithoutReorderingInput()
        {
            var trips = new[] { new Trip("z", "a", 2880, 1, 1), new Trip("a", "Z", 1, 2, 1) };
            var original = (Trip[])trips.Clone();
            var stands = (string[])Stands.Clone();
            var first = Calculate(Pallets, stands, trips);
            Assert.That(Calculate(Pallets, stands, trips).Rows, Is.EqualTo(first.Rows));
            Assert.That(trips, Is.EqualTo(original));
            Assert.That(stands, Is.EqualTo(Stands));
            Assert.That(first.Rows[0].Day, Is.EqualTo(0L));
        }
    }
}
