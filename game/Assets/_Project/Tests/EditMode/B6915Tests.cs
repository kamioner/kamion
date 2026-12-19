using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FlaxOilMidnight;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic trips and prices in PLN grosze.
    public class B6915Tests
    {
        [Test]
        public void PaymentSelectsDayAndPreservesEventOrder()
        {
            var trips = new[]
            {
                new Trip("before", 1439, 900, 999),
                new Trip("z", 1440, 100, 1),
                new Trip("A", 2879, 200, 1),
                new Trip("after", 2880, 700, 999),
                new Trip("pending", null, 800, 999)
            };
            var original = (Trip[])trips.Clone();
            var first = Calculate(1, 250, trips, Feature.Pallets);
            Assert.AreEqual(Verdict.Compatible, first.Status);
            var report = first.Result;
            CollectionAssert.AreEqual(new[] { "z", "A" }, report.TripIds);
            Assert.AreEqual(300, report.RevenueGr);
            Assert.AreEqual(2, report.FuelMl);
            Assert.AreEqual(1, report.FuelCostGr);
            Assert.AreEqual(299, report.NetGr);
            var again = Calculate(1, 250, trips, Feature.Pallets).Result;
            CollectionAssert.AreEqual(report.TripIds, again.TripIds);
            Assert.AreEqual(report.NetGr, again.NetGr);
            CollectionAssert.AreEqual(original, trips);
            Assert.AreEqual(700, Calculate(2, 250, trips, Feature.Pallets).Result.RevenueGr);
        }

        [Test]
        public void LossAndFractionBelowHalf()
        {
            var trips = new[] { new Trip("a", 0, 1, 2499) };
            var report = Calculate(0, 1, trips, Feature.Pallets | Feature.LooseBulk).Result;
            Assert.AreEqual(2, report.FuelCostGr);
            Assert.AreEqual(-1, report.NetGr);
        }

        [Test]
        public void UnpaidOnlyIsAnEmptyReport()
        {
            var report = Calculate(0, 500, new[] { new Trip("u", null, 10, 1000) }, Feature.Pallets).Result;
            Assert.AreEqual(0, report.TripIds.Count);
            Assert.AreEqual(0, report.RevenueGr);
            Assert.AreEqual(0, report.FuelCostGr);
        }

        [Test]
        public void MissingOrInsufficientDeclarationHasNoReport()
        {
            var trips = new[] { new Trip("x", 0, 5, 1) };
            var unknown = Calculate(0, 500, trips, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var rejected = Calculate(0, 500, trips, Feature.None);
            Assert.AreEqual(Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Result);
        }

        [Test]
        public void InvalidInputIsDistinctFromCargoVerdicts()
        {
            var trips = Array.Empty<Trip>();
            Assert.Throws<ArgumentNullException>(() => Calculate(0, 1, null, Feature.Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(-1, 1, trips, Feature.Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(long.MaxValue, 1, trips, Feature.Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(0, 0, trips, Feature.Pallets));
            Assert.Throws<ArgumentException>(() => Calculate(0, 1, new[] { default(Trip) }, null));
            Assert.Throws<ArgumentException>(() => Calculate(0, 1, new[] { new Trip(" ", 0, 1, 1) }, Feature.None));
            var duplicate = new[] { new Trip("x", 0, 1, 1), new Trip("x", null, 1, 1) };
            Assert.Throws<ArgumentException>(() => Calculate(0, 1, duplicate, Feature.Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Paid(-1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Paid(0, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Paid(0, 0, -1));
        }

        private static void Paid(long minute, long revenue, long fuel)
        {
            Calculate(0, 1, new[] { new Trip("x", minute, revenue, fuel) }, Feature.Pallets);
        }

        [Test]
        public void LargeProductsAndCheckedTotals()
        {
            var max = new Trip("a", long.MaxValue, long.MaxValue, long.MaxValue);
            long day = long.MaxValue / 1440;
            var report = Calculate(day, 1000, new[] { max }, Feature.Pallets).Result;
            Assert.AreEqual(long.MaxValue, report.FuelCostGr);
            Assert.AreEqual(0, report.NetGr);
            Assert.Throws<OverflowException>(() => Calculate(day, 1001, new[] { max }, Feature.Pallets));
            var extraRevenue = new Trip("A", long.MaxValue, 1, 0);
            var extraFuel = new Trip("A", long.MaxValue, 0, 1);
            Assert.Throws<OverflowException>(() => Calculate(day, 1, new[] { max, extraRevenue }, Feature.Pallets));
            Assert.Throws<OverflowException>(() => Calculate(day, 1, new[] { max, extraFuel }, Feature.Pallets));
        }
    }
}
