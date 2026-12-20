using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.JudoMidnightLedger;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament trips and settings.
    public class B10515Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Halls = { "a", "Z" };

        [Test]
        public void OnlyPaidTripsContributeToTheirHall()
        {
            var trips = new[]
            {
                new Trip("t3", "a", 9, 100, 25, 1000),
                new Trip("t2", "Z", 9, 1200, 100, 500),
                new Trip("t0", "a", null, 9000, 8000, 7000),
                new Trip("t1", "Z", 10, 800, 50, 1500)
            };
            var result = Calculate(Pallets, 600, Halls, trips);
            Assert.AreEqual(Status.Success, result.State);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(2, result.Rows.Count);
            Assert.AreEqual(("Z", 0L, 2, 2000L, 1350L, 650L), Values(result.Rows[0]));
            Assert.AreEqual(("a", 0L, 1, 100L, 625L, -525L), Values(result.Rows[1]));
        }

        private static (string, long, int, long, long, long) Values(Row row) =>
            (row.HallId, row.Day, row.Count, row.RevenueGr, row.CostGr, row.BalanceGr);

        [Test]
        public void MidnightOpensNextDay()
        {
            var rows = Calculate(Pallets, 600, Halls, new[]
            {
                new Trip("1", "a", 1439, 100, 10, 0),
                new Trip("2", "a", 1440, 200, 30, 0),
                new Trip("3", "a", 2880, 400, 50, 0)
            }).Rows;
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual(("a", 0L, 1, 100L, 10L, 90L), Values(rows[0]));
            Assert.AreEqual(("a", 1L, 1, 200L, 30L, 170L), Values(rows[1]));
            Assert.AreEqual(("a", 2L, 1, 400L, 50L, 350L), Values(rows[2]));
        }

        [Test]
        public void CargoGatePrecedesAccounting()
        {
            var unknown = Calculate(null, 0, null, null);
            Assert.AreEqual(Status.CargoBlocked, unknown.State);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Rows);
            var blocked = Calculate(CargoFit.Feature.None, 600, Halls, new Trip[0]);
            Assert.AreEqual(Status.CargoBlocked, blocked.State);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.IsNull(blocked.Rows);
        }

        [Test]
        public void RejectsInvalidInputWithoutPartialReport()
        {
            var trip = new Trip("1", "a", 0, 10, 0, 0);
            var duplicate = Calculate(Pallets, 600, Halls, new[] { trip, trip });
            Assert.AreEqual(Status.InvalidData, duplicate.State);
            Assert.IsNull(duplicate.Rows);
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, 0, Halls, new[] { trip }).State);
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, 600, new[] { "a", "a" }, new[] { trip }).State);
            foreach (var bad in new[]
            {
                new Trip(" ", "a", 0, 0, 0, 0),
                new Trip("2", "A", 0, 0, 0, 0),
                new Trip("2", "a", -1, 0, 0, 0),
                new Trip("2", "a", 0, -1, 0, 0),
                new Trip("2", "a", 0, 0, -1, 0),
                new Trip("2", "a", 0, 0, 0, -1)
            })
                Assert.AreEqual(Status.InvalidData, Calculate(Pallets, 600, Halls, new[] { trip, bad }).State);
        }

        [Test]
        public void OverflowDiscardsAllRows()
        {
            var max = new Trip("m", "Z", 0, long.MaxValue, long.MaxValue, 0);
            foreach (var next in new[]
            {
                new Trip("n", "Z", 0, 1, 0, 0),
                new Trip("n", "Z", 0, 0, 1, 0),
                new Trip("n", "a", 0, 0, 0, long.MaxValue)
            })
            {
                var result = Calculate(Pallets, long.MaxValue, Halls, new[] { max, next });
                Assert.AreEqual(Status.Overflow, result.State);
                Assert.IsNull(result.Rows);
            }
        }

        [Test]
        public void PriceIsDataAndRoundingIsPerTrip()
        {
            var trips = new[] { new Trip("z", "a", 0, 1, 0, 1), new Trip("b", "a", 0, 1, 0, 1) };
            var original = (Trip[])trips.Clone();
            var first = Calculate(Pallets, 500, Halls, trips);
            Assert.AreEqual(2L, first.Rows[0].CostGr);
            Assert.AreEqual(0L, Calculate(Pallets, 499, Halls, trips).Rows[0].CostGr);
            Assert.AreEqual(Values(first.Rows[0]), Values(Calculate(Pallets, 500, Halls, trips).Rows[0]));
            Assert.AreEqual(original[0], trips[0]);
            Assert.AreEqual(original[1], trips[1]);
        }
    }
}
