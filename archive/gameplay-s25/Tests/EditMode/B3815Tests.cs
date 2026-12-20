using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardPressReceipt;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic deliveries, rates and amounts in grosze.
    public class B3815Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Receipt[] NoReceipts = Array.Empty<Receipt>();
        static readonly Payment[] NoPayments = Array.Empty<Payment>();

        [Test]
        public void JoinsByOrdinalIdAndPreservesInputs()
        {
            var receipts = new[] { new Receipt("a", 12, 35), new Receipt("Z", 5, 10) };
            var payments = new[] { new Payment("Z", 30), new Payment("a", 420), new Payment("Z", 30) };
            var result = Reconcile(Pallets | CargoFit.Feature.Refrigeration, receipts, payments);
            Assert.AreEqual(Status.Success, result.Status);
            Assert.AreEqual(2, result.Rows.Count);
            var first = result.Rows[0];
            Assert.AreEqual("Z", first.DeliveryId);
            Assert.AreEqual(50L, first.DueGr);
            Assert.AreEqual(60L, first.PaidGr);
            Assert.AreEqual(10L, first.DifferenceGr);
            Assert.AreEqual(Match.Overpaid, first.State);
            Assert.AreEqual("a", result.Rows[1].DeliveryId);
            Assert.AreEqual(Match.Exact, result.Rows[1].State);
            Assert.AreEqual(0L, result.Rows[1].DifferenceGr);
            Assert.AreEqual("a", receipts[0].DeliveryId);
            Assert.AreEqual("a", payments[1].DeliveryId);
            Assert.AreEqual(30L, payments[0].PaidGr);
        }

        [Test]
        public void ZeroPaymentIsAnUnderpayment()
        {
            var row = Reconcile(Pallets, new[] { new Receipt("A", 12, 35) },
                new[] { new Payment("A", 0) }).Rows[0];
            Assert.AreEqual(Match.Underpaid, row.State);
            Assert.AreEqual(0L, row.PaidGr);
            Assert.AreEqual(-420L, row.DifferenceGr);
        }

        [Test]
        public void UnmatchedDocumentsKeepOnlyKnownAmounts()
        {
            var result = Reconcile(Pallets, new[] { new Receipt("A", 2, 15) },
                new[] { new Payment("a", 0) });
            Assert.AreEqual(Status.Success, result.Status);
            Assert.AreEqual(2, result.Rows.Count);
            Assert.AreEqual(Match.MissingSettlement, result.Rows[0].State);
            Assert.AreEqual(30L, result.Rows[0].DueGr);
            Assert.IsNull(result.Rows[0].PaidGr);
            Assert.IsNull(result.Rows[0].DifferenceGr);
            Assert.AreEqual(Match.MissingReceipt, result.Rows[1].State);
            Assert.IsNull(result.Rows[1].DueGr);
            Assert.AreEqual(0L, result.Rows[1].PaidGr);
            Assert.IsNull(result.Rows[1].DifferenceGr);
        }

        [Test]
        public void ChecksVehicleBeforeInvalidDocuments()
        {
            Assert.AreEqual(Status.Unknown, Reconcile(null, null, null).Status);
            Assert.AreEqual(Status.Unknown, Reconcile((CargoFit.Feature)128, null, null).Status);
            var blocked = Reconcile(CargoFit.Feature.None, new[] { new Receipt("A", long.MaxValue, 2) }, null);
            Assert.AreEqual(Status.Incompatible, blocked.Status);
            Assert.AreEqual(0, blocked.Rows.Count);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, null, NoPayments).Status);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, NoReceipts, null).Status);
        }

        [Test]
        public void EmptyRegistersHaveNoData()
        {
            var result = Reconcile(Pallets, NoReceipts, NoPayments);
            Assert.AreEqual(Status.NoData, result.Status);
            Assert.AreEqual(0, result.Rows.Count);
        }

        [Test]
        public void RejectsBlankIdsAndDuplicateDefinitions()
        {
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, new[] { default(Receipt) }, NoPayments).Status);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, new[] { new Receipt(" ", 1, 1) }, NoPayments).Status);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, NoReceipts, new[] { new Payment("", 1) }).Status);
            var duplicate = Reconcile(Pallets, new[] { new Receipt("A", 1, 1), new Receipt("A", 2, 1) }, NoPayments);
            Assert.AreEqual(Status.InvalidData, duplicate.Status);
            Assert.AreEqual(0, duplicate.Rows.Count);
        }

        [Test]
        public void RejectsInvalidQuantities()
        {
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, new[] { new Receipt("A", -1, 1) }, NoPayments).Status);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, new[] { new Receipt("A", 1, 0) }, NoPayments).Status);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, new[] { new Receipt("A", 1, -1) }, NoPayments).Status);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, NoReceipts, new[] { new Payment("A", -1) }).Status);
        }

        [Test]
        public void DifferenceFitsAtBothExtremes()
        {
            var rows = Reconcile(Pallets, new[] { new Receipt("A", 0, 1), new Receipt("B", long.MaxValue, 1) },
                new[] { new Payment("A", long.MaxValue), new Payment("B", 0) }).Rows;
            Assert.AreEqual(long.MaxValue, rows[0].DifferenceGr);
            Assert.AreEqual(-long.MaxValue, rows[1].DifferenceGr);
        }

        [Test]
        public void OverflowDiscardsAllRows()
        {
            var due = Reconcile(Pallets, new[] { new Receipt("A", long.MaxValue, 2) }, NoPayments);
            Assert.AreEqual(Status.InvalidData, due.Status);
            Assert.AreEqual(0, due.Rows.Count);
            var paid = Reconcile(Pallets, NoReceipts, new[] { new Payment("A", long.MaxValue), new Payment("A", 1) });
            Assert.AreEqual(Status.InvalidData, paid.Status);
            Assert.AreEqual(0, paid.Rows.Count);
        }
    }
}
