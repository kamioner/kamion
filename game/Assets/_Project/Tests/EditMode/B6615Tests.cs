using System;
using Game.Gameplay;
using NUnit.Framework;
using Trip = Game.Gameplay.DomeLedger.Trip;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample trips and prices.
    public class B6615Tests
    {
        private static Trip Ride(string id, long? minute, long revenue = 10, long ml = 1)
            => new Trip(id, "Firma", minute, revenue, ml);

        private static (Verdict Status, System.Collections.Generic.IReadOnlyList<DomeLedger.Day> Days)
            Report(params Trip[] trips) => DomeLedger.Calculate("Firma", 500, Feature.Pallets, trips);

        [Test]
        public void MidnightAndLoss()
        {
            var result = Report(Ride("b", 1440, 100, 1000), Ride("a", 1439), Ride("c", 0));
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Days.Count);
            Assert.AreEqual(0L, result.Days[0].Index);
            Assert.AreEqual(20L, result.Days[0].RevenueGr);
            Assert.AreEqual(2L, result.Days[0].FuelGr);
            Assert.AreEqual(18L, result.Days[0].BalanceGr);
            Assert.AreEqual(1L, result.Days[1].Index);
            Assert.AreEqual(100L, result.Days[1].RevenueGr);
            Assert.AreEqual(500L, result.Days[1].FuelGr);
            Assert.AreEqual(-400L, result.Days[1].BalanceGr);
        }

        [Test]
        public void UnpaidHasNoCostOrDay()
        {
            Assert.AreEqual(0, Report().Days.Count);
            Assert.AreEqual(0, Report(Ride("a", null)).Days.Count);
            var days = Report(Ride("a", null), Ride("b", 4320)).Days;
            Assert.AreEqual(1, days.Count);
            Assert.AreEqual(3L, days[0].Index);
            Assert.AreEqual(10L, days[0].RevenueGr);
            Assert.AreEqual(1L, days[0].FuelGr);
        }

        [Test]
        public void PriceFromInputAndRoundingBelowHalf()
        {
            var result = DomeLedger.Calculate("Firma", 499, Feature.Pallets | Feature.LooseBulk,
                new[] { Ride("a", 1), Ride("A", 1) });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(0L, result.Days[0].FuelGr);
        }

        [Test]
        public void NoReportWithoutFit()
        {
            var trips = new[] { Ride("a", 0) };
            var unknown = DomeLedger.Calculate("Firma", 500, null, trips);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Days);
            var missing = DomeLedger.Calculate("Firma", 500, Feature.None, trips);
            Assert.AreEqual(Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Days);
            var invalid = DomeLedger.Calculate("Firma", 500, (Feature)8, trips);
            Assert.AreEqual(Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Days);
        }

        [Test]
        public void RejectsDuplicateAndInvalidIds()
        {
            Assert.Throws<ArgumentException>(() => Report(Ride("a", 1), Ride("a", null)));
            Assert.Throws<ArgumentException>(() => Report(Ride("a", 1), Ride("a", 1)));
            Assert.Throws<ArgumentException>(() => Report(Ride(" ", 0)));
            Assert.Throws<ArgumentException>(() => Report(default(Trip)));
            Assert.Throws<ArgumentException>(() => Report(new Trip("a", "firma", 0, 1, 1)));
            Assert.Throws<ArgumentException>(() => DomeLedger.Calculate("", 500, null, Array.Empty<Trip>()));
        }

        [Test]
        public void RejectsInvalidRanges()
        {
            Assert.Throws<ArgumentNullException>(() => Report(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Report(Ride("a", -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Report(Ride("a", 0, -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Report(Ride("a", null, 0, -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                DomeLedger.Calculate("Firma", 0, null, Array.Empty<Trip>()));
        }

        [Test]
        public void WideProductAndOverflow()
        {
            var large = Ride("a", long.MaxValue, long.MaxValue, long.MaxValue);
            Assert.AreEqual(long.MaxValue / 2 + 1, Report(large).Days[0].FuelGr);
            Assert.Throws<OverflowException>(() => Report(large, Ride("b", long.MaxValue)));
            Assert.Throws<OverflowException>(() => Report(large, Ride("b", long.MaxValue, 0, long.MaxValue)));
            Assert.Throws<OverflowException>(() =>
                DomeLedger.Calculate("Firma", 1001, Feature.Pallets, new[] { large }));
        }

        [Test]
        public void RepeatableWithoutReordering()
        {
            var trips = new[] { Ride("z", 2000), Ride("a", 1) };
            var copy = (Trip[])trips.Clone();
            var first = Report(trips);
            var second = Report(trips);
            CollectionAssert.AreEqual(copy, trips);
            CollectionAssert.AreEqual(first.Days, second.Days);
        }
    }
}
