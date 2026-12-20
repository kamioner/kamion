using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BirdingMidnightLedger;

namespace Game.Tests.EditMode
{
    // Fikcyjne dane zlotu — WORKING_VALUE.
    public class B10715Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Points = { "a", "Z" };

        private static void CheckRow(Row row, long day, string point, int count,
            long revenue, long cost, long balance)
        {
            Assert.AreEqual(day, row.Day);
            Assert.AreEqual(point, row.PointId);
            Assert.AreEqual(count, row.Count);
            Assert.AreEqual(revenue, row.RevenueGr);
            Assert.AreEqual(cost, row.CostGr);
            Assert.AreEqual(balance, row.BalanceGr);
        }

        [Test]
        public void GroupsPaidTripsAndRepeatsWithoutReorderingInput()
        {
            var trips = new[]
            {
                new Trip("t3", "a", 0, 500, 300),
                new Trip("t1", "Z", 0, 200, 330),
                new Trip("t2", "a", null, 800, 700),
                new Trip("t4", "a", 65, 110, 50)
            };
            var original = (Trip[])trips.Clone();
            for (int pass = 0; pass < 2; pass++)
            {
                var result = Calculate(Pallets, Points, trips);
                Assert.AreEqual(Status.Success, result.State);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
                Assert.AreEqual(2, result.Rows.Count);
                CheckRow(result.Rows[0], 0, "Z", 1, 200, 330, -130);
                CheckRow(result.Rows[1], 0, "a", 2, 610, 350, 260);
                CollectionAssert.AreEqual(original, trips);
                CollectionAssert.AreEqual(new[] { "a", "Z" }, Points);
            }
        }

        [Test]
        public void MidnightStartsNextPaymentDay()
        {
            var result = Calculate(Pallets, Points, new[]
            {
                new Trip("1", "a", 1439, 120, 10),
                new Trip("2", "a", 1440, 250, 40),
                new Trip("3", "a", 2880, 300, 30)
            });
            Assert.AreEqual(3, result.Rows.Count);
            CheckRow(result.Rows[0], 0, "a", 1, 120, 10, 110);
            CheckRow(result.Rows[1], 1, "a", 1, 250, 40, 210);
            CheckRow(result.Rows[2], 2, "a", 1, 300, 30, 270);
        }

        [Test]
        public void UnpaidOnlyProducesEmptyReport()
        {
            var result = Calculate(Pallets, Points, new[] { new Trip("1", "a", null, 20, 50) });
            Assert.AreEqual(Status.Success, result.State);
            Assert.AreEqual(0, result.Rows.Count);
        }

        [Test]
        public void ChecksCargoBeforeInput()
        {
            var unknown = Calculate(null, null, null);
            Assert.AreEqual(Status.CargoBlocked, unknown.State);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Rows);
            var blocked = Calculate(CargoFit.Feature.None, Points, new Trip[0]);
            Assert.AreEqual(Status.CargoBlocked, blocked.State);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.IsNull(blocked.Rows);
        }

        [Test]
        public void RejectsInvalidManifestAndTrips()
        {
            void Invalid(string[] points, params Trip[] trips)
            {
                var result = Calculate(Pallets, points, trips);
                Assert.AreEqual(Status.InvalidData, result.State);
                Assert.IsNull(result.Rows);
            }
            Invalid(null);
            Invalid(Points, null);
            Invalid(new[] { "a", "a" });
            Invalid(new[] { " " });
            Invalid(Points, new Trip(" ", "a", 0, 1, 0));
            Invalid(Points, new Trip("1", "A", 0, 1, 0));
            Invalid(Points, new Trip("1", "a", -1, 1, 0));
            Invalid(Points, new Trip("1", "a", 0, -1, 0));
            Invalid(Points, new Trip("1", "a", 0, 1, -1));
            Invalid(Points, new Trip("1", "a", 0, 1, 0), new Trip("1", "Z", null, 1, 0));
        }

        [Test]
        public void RejectsOverflowWithoutPartialRows()
        {
            foreach (var extra in new[] { new Trip("2", "a", 1, 1, 0), new Trip("2", "a", 1, 0, 1) })
            {
                var result = Calculate(Pallets, Points, new[]
                {
                    new Trip("1", "a", 0, long.MaxValue, long.MaxValue), extra
                });
                Assert.AreEqual(Status.Overflow, result.State);
                Assert.IsNull(result.Rows);
            }
        }
    }
}
