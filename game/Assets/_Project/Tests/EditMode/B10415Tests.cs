using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PetanqueMidnightLedger;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament trips, amounts in grosze.
    public class B10415Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Courts = { "a", "Z" };

        private static void Check(Row row, long day, string court, int count,
            long revenue, long cost, long balance)
        {
            Assert.AreEqual(day, row.Day);
            Assert.AreEqual(court, row.CourtId);
            Assert.AreEqual(count, row.Count);
            Assert.AreEqual(revenue, row.RevenueGr);
            Assert.AreEqual(cost, row.CostGr);
            Assert.AreEqual(balance, row.BalanceGr);
        }

        [Test]
        public void GroupsPaidTripsAndRepeatsWithoutMutation()
        {
            var trips = new[]
            {
                new Trip("t3", "a", 0, 100, 150),
                new Trip("t2", "Z", 50, 900, 200),
                new Trip("t4", "Z", null, 999, 888),
                new Trip("t1", "Z", 50, 300, 10)
            };
            var original = (Trip[])trips.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Build(Pallets, Courts, trips);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                Assert.AreEqual(2, result.Rows.Count);
                Check(result.Rows[0], 0, "Z", 2, 1200, 210, 990);
                Check(result.Rows[1], 0, "a", 1, 100, 150, -50);
                for (int j = 0; j < trips.Length; j++) Assert.AreEqual(original[j], trips[j]);
                Assert.AreEqual("a", Courts[0]);
                Assert.AreEqual("Z", Courts[1]);
            }
        }

        [Test]
        public void MidnightStartsNextDay()
        {
            var rows = Build(Pallets, Courts, new[]
            {
                new Trip("x", "a", 1439, 20, 3),
                new Trip("y", "a", 1440, 30, 4)
            }).Rows;
            Assert.AreEqual(2, rows.Count);
            Check(rows[0], 0, "a", 1, 20, 3, 17);
            Check(rows[1], 1, "a", 1, 30, 4, 26);
        }

        [Test]
        public void UnpaidOnlyProducesEmptyReport()
        {
            Assert.AreEqual(0, Build(Pallets, Courts, new[] { new Trip("t", "Z", null, 1, 2) }).Rows.Count);
        }

        [Test]
        public void ChecksPalletsBeforeReadingData()
        {
            var unknown = Build(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Rows);
            var blocked = Build(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Rows);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var t = new Trip("t", "Z", 1, 1, 1);
            Assert.Throws<ArgumentNullException>(() => Build(Pallets, null, new[] { t }));
            Assert.Throws<ArgumentNullException>(() => Build(Pallets, Courts, null));
            Assert.Throws<ArgumentException>(() => Build(Pallets, new[] { "Z", "Z" }, new[] { t }));
            Assert.Throws<ArgumentException>(() => Build(Pallets, Courts, new[] { t, t }));
            Assert.Throws<ArgumentException>(() => Build(Pallets, Courts, new[] { new Trip(" ", "Z", 0, 0, 0) }));
            Assert.Throws<ArgumentException>(() => Build(Pallets, Courts, new[] { new Trip("t", "z", 0, 0, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build(Pallets, Courts, new[] { new Trip("t", "Z", -1, 0, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build(Pallets, Courts, new[] { new Trip("t", "Z", 0, -1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build(Pallets, Courts, new[] { new Trip("t", "Z", 0, 0, -1) }));
        }

        [Test]
        public void RejectsOverflowInEitherTotal()
        {
            var t = new Trip("t", "Z", 0, 1, 1);
            Assert.Throws<OverflowException>(() => Build(Pallets, Courts, new[] { t, new Trip("r", "Z", 1, long.MaxValue, 0) }));
            Assert.Throws<OverflowException>(() => Build(Pallets, Courts, new[] { t, new Trip("c", "Z", 1, 0, long.MaxValue) }));
        }
    }
}
