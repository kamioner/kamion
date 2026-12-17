using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardPressReceipt
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoData, Success }
        public enum Match { MissingReceipt, MissingSettlement, Underpaid, Exact, Overpaid }

        public readonly struct Receipt
        {
            public readonly string DeliveryId;
            public readonly long AcceptedKg;
            public readonly long RateGrPerKg;

            public Receipt(string deliveryId, long acceptedKg, long rateGrPerKg)
            {
                DeliveryId = deliveryId;
                AcceptedKg = acceptedKg;
                RateGrPerKg = rateGrPerKg;
            }
        }

        public readonly struct Payment
        {
            public readonly string DeliveryId;
            public readonly long PaidGr;

            public Payment(string deliveryId, long paidGr)
            {
                DeliveryId = deliveryId;
                PaidGr = paidGr;
            }
        }

        public readonly struct Row
        {
            public readonly string DeliveryId;
            public readonly long? DueGr;
            public readonly long? PaidGr;
            public long? DifferenceGr => PaidGr - DueGr;
            public Match State => !DueGr.HasValue ? Match.MissingReceipt
                : !PaidGr.HasValue ? Match.MissingSettlement
                : PaidGr < DueGr ? Match.Underpaid
                : PaidGr > DueGr ? Match.Overpaid : Match.Exact;

            internal Row(string deliveryId, long? dueGr, long? paidGr)
            {
                DeliveryId = deliveryId;
                DueGr = dueGr;
                PaidGr = paidGr;
            }
        }

        // One receipt defines the terms per delivery. Each payment is a separate event.
        public static (Status Status, IReadOnlyList<Row> Rows) Reconcile(
            CargoFit.Feature? declared, IReadOnlyList<Receipt> receipts, IReadOnlyList<Payment> payments)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Unknown ? Status.Unknown : Status.Incompatible,
                    Array.Empty<Row>());
            if (receipts == null || payments == null)
                return (Status.InvalidData, Array.Empty<Row>());
            if (receipts.Count == 0 && payments.Count == 0)
                return (Status.NoData, Array.Empty<Row>());

            var rows = new SortedDictionary<string, Row>(StringComparer.Ordinal);
            try
            {
                foreach (var receipt in receipts)
                {
                    string id = receipt.DeliveryId;
                    if (string.IsNullOrWhiteSpace(id) || receipt.AcceptedKg < 0 ||
                        receipt.RateGrPerKg <= 0 || rows.ContainsKey(id))
                        return (Status.InvalidData, Array.Empty<Row>());

                    long due = checked(receipt.AcceptedKg * receipt.RateGrPerKg);
                    rows.Add(id, new Row(id, due, null));
                }

                foreach (var payment in payments)
                {
                    string id = payment.DeliveryId;
                    if (string.IsNullOrWhiteSpace(id) || payment.PaidGr < 0)
                        return (Status.InvalidData, Array.Empty<Row>());

                    rows.TryGetValue(id, out var previous);
                    long paid = checked((previous.PaidGr ?? 0) + payment.PaidGr);
                    rows[id] = new Row(id, previous.DueGr, paid);
                }
            }
            catch (OverflowException)
            {
                return (Status.InvalidData, Array.Empty<Row>());
            }

            return (Status.Success, new List<Row>(rows.Values).AsReadOnly());
        }
    }
}
