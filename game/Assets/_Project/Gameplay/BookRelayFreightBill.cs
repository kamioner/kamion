using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookRelayFreightBill
    {
        // One final decision per crate, in delivery order.
        public readonly struct Receipt
        {
            public readonly string CrateId;
            public readonly bool Accepted;

            public Receipt(string crateId, bool accepted)
            {
                CrateId = crateId;
                Accepted = accepted;
            }
        }

        public readonly struct Bill
        {
            public readonly int AcceptedCount;
            public readonly IReadOnlyList<string> BilledCrateIds;
            public readonly long TotalGrosze;

            internal Bill(int acceptedCount, List<string> billed, long totalGrosze)
            {
                AcceptedCount = acceptedCount;
                BilledCrateIds = billed.AsReadOnly();
                TotalGrosze = totalGrosze;
            }
        }

        public static (CargoFit.Verdict Status, Bill? Result) Calculate(
            CargoFit.Feature? declared, long baseGrosze, long perCrateGrosze,
            int crateLimit, IReadOnlyList<Receipt> receipts)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (baseGrosze < 0) throw new ArgumentOutOfRangeException(nameof(baseGrosze));
            if (perCrateGrosze < 0) throw new ArgumentOutOfRangeException(nameof(perCrateGrosze));
            if (crateLimit < 0) throw new ArgumentOutOfRangeException(nameof(crateLimit));
            if (receipts == null) throw new ArgumentNullException(nameof(receipts));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var billed = new List<string>();
            int accepted = 0;
            foreach (var receipt in receipts)
            {
                string id = receipt.CrateId;
                if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !seen.Add(id))
                    throw new ArgumentException("Expected a unique, nonblank, trimmed crate ID.", nameof(receipts));

                if (!receipt.Accepted) continue;
                accepted++;
                if (billed.Count < crateLimit) billed.Add(id);
            }

            long total = checked(baseGrosze + perCrateGrosze * billed.Count);
            return (status, new Bill(accepted, billed, total));
        }
    }
}
