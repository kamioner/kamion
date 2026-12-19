using System;
using Game.Gameplay;
using NUnit.Framework;
using Entry = Game.Gameplay.ClockDialLedger.Entry;

namespace Game.Tests
{
    // All sample invoices and simulation times are WORKING_VALUE.
    public class B7515Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GroupsByDayAndTowerInFirstPaymentOrder()
        {
            var input = new[]
            {
                new Entry("a", "X", "s2", 20, 12),
                new Entry("Z", "X", "s1", 10, 12),
                new Entry("A", "Y", "s1", 40, 12),
                new Entry("B", "X", "s3", 60, 11)
            };
            var result = ClockDialLedger.Settle(Pallets | CargoFit.Feature.LooseBulk, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Reports.Count);
            var first = result.Reports[0];
            Assert.AreEqual("X", first.TowerId);
            Assert.AreEqual(90L, first.TotalGrosze);
            Assert.AreEqual(3, first.Payments.Count);
            Assert.AreEqual("B", first.Payments[0].InvoiceId);
            Assert.AreEqual("Z", first.Payments[1].InvoiceId);
            Assert.AreEqual("a", first.Payments[2].InvoiceId);
            Assert.AreEqual("Y", result.Reports[1].TowerId);
            Assert.AreEqual(40L, result.Reports[1].TotalGrosze);
        }

        [Test]
        public void RetryAfterMidnightDoesNotMovePayment()
        {
            var input = new[]
            {
                new Entry("1", "T", "s", 80, 1441),
                new Entry("2", "T", "b", 50, 1440),
                new Entry("1", "T", "s", 80, 1439),
                new Entry("1", "T", "s", 80, 1439),
                new Entry("3", "T", "c", 30, null)
            };
            var original = (Entry[])input.Clone();
            for (int i = 0; i < 2; i++)
            {
                var reports = ClockDialLedger.Settle(Pallets, input).Reports;
                Assert.AreEqual(2, reports.Count);
                Assert.AreEqual(0L, reports[0].Day);
                Assert.AreEqual(80L, reports[0].TotalGrosze);
                Assert.AreEqual(1439L, reports[0].Payments[0].PaidMinute);
                Assert.AreEqual(1L, reports[1].Day);
                Assert.AreEqual(50L, reports[1].TotalGrosze);
                Assert.AreEqual("b", reports[1].Payments[0].StageId);
                for (int j = 0; j < input.Length; j++)
                    Assert.AreEqual(original[j], input[j]);
            }
        }

        [Test]
        public void UnpaidStageDoesNotReserveFirstConfirmation()
        {
            var unpaid = new Entry("1", "T", "s", 80, null);
            var paid = new Entry("1", "T", "s", 80, 0);
            Assert.AreEqual(0, ClockDialLedger.Settle(Pallets, Array.Empty<Entry>()).Reports.Count);
            Assert.AreEqual(0, ClockDialLedger.Settle(Pallets, new[] { unpaid }).Reports.Count);
            var reports = ClockDialLedger.Settle(Pallets, new[] { unpaid, paid, unpaid }).Reports;
            Assert.AreEqual(1, reports.Count);
            Assert.AreEqual(80L, reports[0].TotalGrosze);
        }

        [Test]
        public void CargoGatePrecedesHistoryValidation()
        {
            var unknown = ClockDialLedger.Settle(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Reports);
            var invalid = ClockDialLedger.Settle((CargoFit.Feature)128, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Reports);
            var missing = ClockDialLedger.Settle(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Reports);
        }

        [Test]
        public void RejectsConflictingInvoiceEvenOnLaterDay()
        {
            var first = new Entry("1", "T", "s", 80, 1);
            foreach (var other in new[]
            {
                new Entry("1", "T", "s", 81, 1440),
                new Entry("1", "t", "s", 80, 1440),
                new Entry("1", "T", "b", 80, null)
            })
                Assert.Throws<ArgumentException>(() => ClockDialLedger.Settle(Pallets, new[] { first, other }));
        }

        [Test]
        public void RejectsInvalidHistory()
        {
            Assert.Throws<ArgumentNullException>(() => ClockDialLedger.Settle(Pallets, null));
            foreach (var bad in new[]
            {
                new Entry(null, "T", "s", 1, 0),
                new Entry("1", " ", "s", 1, 0),
                new Entry("1", "T", "s ", 1, 0),
                new Entry("1", "T", "s", 0, null),
                new Entry("1", "T", "s", -1, 0),
                new Entry("1", "T", "s", 1, -1)
            })
                Assert.Throws<ArgumentException>(() => ClockDialLedger.Settle(Pallets, new[] { bad }));
        }

        [Test]
        public void ChecksOverflowPerGroup()
        {
            var max = new Entry("1", "T", "s", long.MaxValue, long.MaxValue);
            var extra = new Entry("2", "T", "b", 1, long.MaxValue);
            var reports = ClockDialLedger.Settle(Pallets, new[] { max, max }).Reports;
            Assert.AreEqual(long.MaxValue, reports[0].TotalGrosze);
            Assert.AreEqual(long.MaxValue / 1440, reports[0].Day);
            Assert.Throws<OverflowException>(() => ClockDialLedger.Settle(Pallets, new[] { max, extra }));
        }
    }
}
