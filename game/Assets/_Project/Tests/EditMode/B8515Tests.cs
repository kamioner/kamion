using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RailExpoFee;

namespace Game.Tests
{
    // WORKING_VALUE: all scenario inputs are fictional.
    public sealed class B8515Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MidnightStartsNextDay()
        {
            var result = Settle(Pallets, 620, new[] {
                new Entry("fuel", 1440, Kind.Fuel, fuelMl: 1500),
                new Entry("trip", 1439, Kind.PaidTrip, 2500),
                new Entry("fee", 0, Kind.Expense, 300)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Days.Count);
            var first = result.Days[0];
            var next = result.Days[1];
            Assert.AreEqual((0L, 2500L, 300L, 2200L),
                (first.DayIndex, first.RevenueGrosze, first.CostGrosze, first.NetGrosze));
            Assert.AreEqual((1L, 0L, 930L, -930L),
                (next.DayIndex, next.RevenueGrosze, next.CostGrosze, next.NetGrosze));
        }

        [Test]
        public void RoundEachPurchase()
        {
            var days = Settle(Pallets, 1, new[] {
                new Entry("a", 0, Kind.Fuel, fuelMl: 500),
                new Entry("b", 1, Kind.Fuel, fuelMl: 500),
                new Entry("c", 2, Kind.Fuel, fuelMl: 499)
            }).Days;
            Assert.AreEqual(2L, days.Single().CostGrosze);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Settle(null, 0, null);
            var missing = Settle(CargoFit.Feature.None, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Days);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Days);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Settle((CargoFit.Feature)128, 0, null).Status);
        }

        [Test]
        public void RepeatableOrdinalOrderPreservesInput()
        {
            var input = new[] {
                new Entry("a", 7, Kind.Expense, 4),
                new Entry("Z", 7, Kind.PaidTrip, 8),
                new Entry("z", 6, Kind.PaidTrip, 5)
            };
            for (int i = 0; i < 2; i++)
            {
                var day = Settle(Pallets, 1, input).Days.Single();
                Assert.AreEqual("z,Z,a", string.Join(",", day.Entries.Select(e => e.Id)));
                Assert.AreEqual(9L, day.NetGrosze);
                Assert.AreEqual("a,Z,z", string.Join(",", input.Select(e => e.Id)));
            }
        }

        [Test]
        public void DuplicateAcrossDaysAndKinds()
        {
            Assert.Throws<ArgumentException>(() => Settle(Pallets, 1, new[] {
                new Entry("x", 0, Kind.PaidTrip, 1),
                new Entry("x", 1440, Kind.Expense, 1)
            }));
        }

        [Test]
        public void InvalidData()
        {
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Settle(Pallets, 0, Array.Empty<Entry>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Settle(Pallets, 1,
                new[] { new Entry("x", -1, Kind.Expense, 1) }));
            foreach (var invalid in new[] {
                default(Entry), new Entry(" ", 0, Kind.Expense, 1),
                new Entry("x", 0, (Kind)99, 1), new Entry("x", 0, Kind.PaidTrip, -1),
                new Entry("x", 0, Kind.Expense), new Entry("x", 0, Kind.Fuel, fuelMl: -1),
                new Entry("x", 0, Kind.Fuel, 1, 1), new Entry("x", 0, Kind.Expense, 1, 1)
            })
                Assert.Throws<ArgumentException>(() => Settle(Pallets, 1, new[] { invalid }));
        }

        [Test]
        public void ExactLimitsAndOverflow()
        {
            var fuel = new Entry("f", 0, Kind.Fuel, fuelMl: long.MaxValue);
            Assert.AreEqual(long.MaxValue, Settle(Pallets, 1000, new[] { fuel }).Days.Single().CostGrosze);
            Assert.Throws<OverflowException>(() => Settle(Pallets, 1001, new[] { fuel }));
            Assert.Throws<OverflowException>(() => Settle(Pallets, 1000,
                new[] { fuel, new Entry("x", 0, Kind.Expense, 1) }));
            Assert.Throws<OverflowException>(() => Settle(Pallets, 1, new[] {
                new Entry("x", 0, Kind.PaidTrip, long.MaxValue), new Entry("y", 1, Kind.PaidTrip, 1)
            }));
        }

        [Test]
        public void EmptyAndSparseDays()
        {
            Assert.AreEqual(0, Settle(Pallets, 1, Array.Empty<Entry>()).Days.Count);
            Assert.AreEqual(long.MaxValue / 1440, Settle(Pallets, 1,
                new[] { new Entry("x", long.MaxValue, Kind.Expense, 1) }).Days.Single().DayIndex);
        }
    }
}
