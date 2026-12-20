using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FloorballNightLedger;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament data, amounts in grosze.
    public class B9915Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Halls = { "a", "Z" };

        private static void CheckRow(Row row, long day, string hall, int count,
            long revenue, long cost, long balance)
        {
            Assert.That(row.Day, Is.EqualTo(day));
            Assert.That(row.HallId, Is.EqualTo(hall));
            Assert.That(row.Count, Is.EqualTo(count));
            Assert.That(row.RevenueGr, Is.EqualTo(revenue));
            Assert.That(row.CostGr, Is.EqualTo(cost));
            Assert.That(row.BalanceGr, Is.EqualTo(balance));
        }

        [Test]
        public void GroupsPaidTripsOnlyAndRepeatsWithoutReorderingInput()
        {
            var trips = new[] {
                new Trip("b", "a", 1600, 100, 120),
                new Trip("c", "a", null, 999, 888),
                new Trip("d", "Z", 1600, 80, 90),
                new Trip("a", "a", 1600, 300, 10)
            };
            var original = (Trip[])trips.Clone();
            var result = Calculate(Pallets, Halls, trips);
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Rows.Count, Is.EqualTo(2));
            CheckRow(result.Rows[0], 1, "Z", 1, 80, 90, -10);
            CheckRow(result.Rows[1], 1, "a", 2, 400, 130, 270);
            Assert.That(Calculate(Pallets, Halls, trips).Rows, Is.EqualTo(result.Rows));
            Assert.That(trips, Is.EqualTo(original));
            Assert.That(Halls, Is.EqualTo(new[] { "a", "Z" }));
        }

        [Test]
        public void MidnightStartsNextDay()
        {
            var rows = Calculate(Pallets, Halls, new[] {
                new Trip("x", "Z", 1440, 25, 4),
                new Trip("y", "Z", 1439, 20, 3),
                new Trip("z", "Z", 2880, 30, 5)
            }).Rows;
            Assert.That(rows.Count, Is.EqualTo(3));
            CheckRow(rows[0], 0, "Z", 1, 20, 3, 17);
            CheckRow(rows[1], 1, "Z", 1, 25, 4, 21);
            CheckRow(rows[2], 2, "Z", 1, 30, 5, 25);
        }

        [Test]
        public void UnpaidProducesEmptyReport()
        {
            Assert.That(Calculate(Pallets, Halls, new[] {
                new Trip("x", "a", null, 1, 2)
            }).Rows, Is.Empty);
        }

        [Test]
        public void CargoRefusalPrecedesManifestValidation()
        {
            var unknown = Calculate(null, null, null);
            Assert.That(unknown.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Rows, Is.Null);
            var refused = Calculate(CargoFit.Feature.None, null, null);
            Assert.That(refused.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(refused.Rows, Is.Null);
        }

        [Test]
        public void RejectsInvalidManifest()
        {
            var trip = new Trip("x", "Z", 0, 0, 0);
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, new[] { trip }));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, Halls, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { "Z", "Z" }, new[] { trip }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { "z" }, new[] { trip }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Halls, new[] { trip, trip }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Halls, new[] { new Trip(" ", "a", 0, 1, 2) }));
        }

        [TestCase(-1, 0, 0)]
        [TestCase(0, -1, 0)]
        [TestCase(0, 0, -1)]
        public void RejectsNegativeValues(int minute, int revenue, int cost)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Halls,
                new[] { new Trip("x", "a", minute, revenue, cost) }));
        }

        [TestCase(1, 0)]
        [TestCase(0, 1)]
        public void DetectsOverflow(int revenue, int cost)
        {
            Assert.Throws<OverflowException>(() => Calculate(Pallets, Halls, new[] {
                new Trip("x", "Z", 0, long.MaxValue, long.MaxValue),
                new Trip("y", "Z", 0, revenue, cost)
            }));
        }
    }
}
