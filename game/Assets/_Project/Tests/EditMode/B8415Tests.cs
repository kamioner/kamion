using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MicrofilmNightLedger;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional payments, rates and times.
    public class B8415Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly (string, long?, long)[] payments =
            { ("b", 1440, 100), ("a", 1439, 20), ("c", null, 300), ("A", 1440, 7) };
        readonly (string, long, long, long)[] stops =
            { ("y", 1445, 1446, 2), ("x", 1430, 1445, 3) };

        [Test]
        public void MidnightSplitsCostAndAssignsPaymentOnce()
        {
            var first = Calculate(Pallets, 0, payments, stops);
            var second = Calculate(Pallets, 1, payments, stops).Result.Value;
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            var day = first.Result.Value;
            Assert.AreEqual(20L, day.RevenueGr);
            Assert.AreEqual(30L, day.CostGr);
            Assert.AreEqual(-10L, day.NetGr);
            Assert.AreEqual(107L, second.RevenueGr);
            Assert.AreEqual(17L, second.CostGr);
            Assert.AreEqual(90L, second.NetGr);
            Assert.AreEqual(15L * 3 + 2, day.CostGr + second.CostGr);
        }

        [Test]
        public void FullDayAndTouchingIntervals()
        {
            var report = Calculate(Pallets, 1, payments, new[] {
                ("a", 0L, 1440L, long.MaxValue), ("b", 1L, 3000L, 2L),
                ("c", 2880L, 3000L, long.MaxValue) }).Result.Value;
            Assert.AreEqual(2880L, report.CostGr);
            Assert.AreEqual(0L, Calculate(Pallets, 2, payments, stops).Result.Value.NetGr);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Calculate(null, -1, null, null);
            var rejected = Calculate(CargoFit.Feature.None, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Result);
        }

        [Test]
        public void InvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, 0, null, stops));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, -1, payments, stops));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, new[] { payments[0], payments[0] }, stops));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, payments, new[] { stops[0], stops[0] }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, payments, new[] { (" ", 0L, 1L, 0L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, new[] { ("p", (long?)-1, 0L) }, stops));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, new[] { ("p", (long?)1, -1L) }, stops));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, payments, new[] { ("s", 1L, 1L, 0L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, payments, new[] { ("s", 0L, 1L, -1L) }));
        }

        [Test]
        public void OverflowIsReported()
        {
            Assert.Throws<OverflowException>(() => Calculate(Pallets, long.MaxValue, payments, stops));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, long.MaxValue / 1440, payments, stops));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, payments, new[] { ("s", 0L, 2L, long.MaxValue) }));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0,
                new[] { ("a", (long?)0, long.MaxValue), ("b", (long?)1, 1L) }, stops));
        }

        [Test]
        public void RepeatableWithoutReordering()
        {
            var before = (Array)payments.Clone();
            var parked = (Array)stops.Clone();
            var first = Calculate(Pallets, 1, payments, stops);
            Assert.AreEqual(first, Calculate(Pallets, 1, payments, stops));
            CollectionAssert.AreEqual(before, payments);
            CollectionAssert.AreEqual(parked, stops);
        }
    }
}
