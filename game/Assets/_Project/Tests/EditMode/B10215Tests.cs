using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArcheryMidnightLedger;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament trips, amounts in grosz.
    public class B10215Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly string[] Tracks = { "a", "Z" };

        [Test]
        public void GroupsPaidTripsOnlyAndRepeatsWithoutMutation()
        {
            var trips = new[] {
                new Trip("3", "a", 9, 500, 60), new Trip("2", "Z", 9, 10, 30),
                new Trip("1", "a", 12, 400, 50), new Trip("4", "a", null, 800, 700)
            };
            var original = (Trip[])trips.Clone();
            var result = Calculate(Pallets, Tracks, trips);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Rows.Count);
            Check(result.Rows[0], 0, "Z", 1, 10, 30, -20);
            Check(result.Rows[1], 0, "a", 2, 900, 110, 790);
            Assert.AreEqual(result.Rows, Calculate(Pallets, Tracks, trips).Rows);
            Assert.AreEqual(original, trips);
            Assert.AreEqual(new[] { "a", "Z" }, Tracks);
        }

        static void Check(Row row, long day, string track, int count, long revenue, long cost, long balance)
        {
            Assert.AreEqual(day, row.Day);
            Assert.AreEqual(track, row.TrackId);
            Assert.AreEqual(count, row.Count);
            Assert.AreEqual(revenue, row.RevenueGrosz);
            Assert.AreEqual(cost, row.CostGrosz);
            Assert.AreEqual(balance, row.BalanceGrosz);
        }

        [Test]
        public void MidnightStartsNextDay()
        {
            var rows = Calculate(Pallets, Tracks, new[] {
                new Trip("x", "a", 1439, 5, 2), new Trip("y", "a", 1440, 7, 3),
                new Trip("z", "a", 2880, 0, 1)
            }).Rows;
            Assert.AreEqual(3, rows.Count);
            Check(rows[0], 0, "a", 1, 5, 2, 3);
            Check(rows[1], 1, "a", 1, 7, 3, 4);
            Check(rows[2], 2, "a", 1, 0, 1, -1);
        }

        [Test]
        public void UnpaidProducesEmptyReport()
        {
            Assert.AreEqual(0, Calculate(Pallets, Tracks, new[] { new Trip("x", "a", null, 1, 1) }).Rows.Count);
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
        public void RejectsInvalidInputs()
        {
            var x = new Trip("x", "a", 0, 1, 1);
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, Tracks, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { "a", "a" }, new[] { x }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Tracks, new[] { x, x }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Tracks, new[] { new Trip(" ", "a", 0, 0, 0) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Tracks, new[] { new Trip("x", "A", 0, 0, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Tracks, new[] { new Trip("x", "a", -1, 0, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Tracks, new[] { new Trip("x", "a", 0, -1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Tracks, new[] { new Trip("x", "a", 0, 0, -1) }));
        }

        [Test]
        public void ChecksBothTotals()
        {
            var x = new Trip("x", "a", 0, 1, 1);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, Tracks, new[] { x, new Trip("y", "a", 1, long.MaxValue, 0) }));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, Tracks, new[] { x, new Trip("y", "a", 1, 0, long.MaxValue) }));
        }
    }
}
