using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiaryReceipt
    {
        public enum Status { Unknown, Incompatible, InvalidData, Overconfirmed, Reconciled }

        public readonly struct Shipment
        {
            public readonly string Sku;
            public readonly long Sent;

            public Shipment(string sku, long sent)
            {
                Sku = sku;
                Sent = sent;
            }
        }

        // One ID identifies one SKU and both counts for the entire trip.
        public readonly struct Receipt
        {
            public readonly string Id, Sku;
            public readonly long Accepted, Returned;

            public Receipt(string id, string sku, long accepted, long returned)
            {
                Id = id;
                Sku = sku;
                Accepted = accepted;
                Returned = returned;
            }
        }

        public readonly struct Balance
        {
            public readonly string Sku;
            public readonly long Sent, Accepted, Returned;
            public long Outstanding => Sent - Accepted - Returned;

            internal Balance(string sku, long sent, long accepted, long returned)
            {
                Sku = sku;
                Sent = sent;
                Accepted = accepted;
                Returned = returned;
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<Balance> Rows { get; }

            internal Result(Status state, IReadOnlyList<Balance> rows = null)
            {
                State = state;
                Rows = rows ?? Array.Empty<Balance>();
            }
        }

        // Reconciled includes partial deliveries. Overconfirmed means valid
        // events cannot fit the manifest. Neither failure returns partial rows.
        public static Result Reconcile(CargoFit.Feature? declared,
            IReadOnlyList<Shipment> manifest, IReadOnlyList<Receipt> receipts)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (verdict != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);
            if (manifest == null || manifest.Count == 0 || receipts == null)
                return new Result(Status.InvalidData);

            var rows = new SortedDictionary<string, Balance>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                if (string.IsNullOrWhiteSpace(item.Sku) || item.Sent <= 0 || rows.ContainsKey(item.Sku))
                    return new Result(Status.InvalidData);
                rows.Add(item.Sku, new Balance(item.Sku, item.Sent, 0, 0));
            }

            // Validate first so conflicting IDs take precedence regardless of event order.
            var unique = new Dictionary<string, Receipt>(StringComparer.Ordinal);
            foreach (var r in receipts)
            {
                if (string.IsNullOrWhiteSpace(r.Id) || string.IsNullOrWhiteSpace(r.Sku) ||
                    !rows.ContainsKey(r.Sku) || r.Accepted < 0 || r.Returned < 0 ||
                    (r.Accepted == 0 && r.Returned == 0))
                    return new Result(Status.InvalidData);

                if (unique.TryGetValue(r.Id, out var previous))
                {
                    if (previous.Sku != r.Sku || previous.Accepted != r.Accepted ||
                        previous.Returned != r.Returned)
                        return new Result(Status.InvalidData);
                }
                else unique.Add(r.Id, r);
            }

            foreach (var r in unique.Values)
            {
                var row = rows[r.Sku];
                // Bound both additions without ever summing unchecked input counts.
                long remaining = row.Outstanding;
                if (r.Accepted > remaining || r.Returned > remaining - r.Accepted)
                    return new Result(Status.Overconfirmed);

                rows[r.Sku] = new Balance(r.Sku, row.Sent,
                    row.Accepted + r.Accepted, row.Returned + r.Returned);
            }
            return new Result(Status.Reconciled, new List<Balance>(rows.Values).AsReadOnly());
        }
    }
}
