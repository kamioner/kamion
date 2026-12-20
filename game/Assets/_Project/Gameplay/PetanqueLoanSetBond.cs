using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PetanqueLoanSetBond
    {
        public enum Status { Unknown, Incompatible, InvalidData, Settled }

        public readonly struct Settlement
        {
            public readonly long TotalGr;
            public readonly long ReleasedGr;
            public readonly long RetainedGr;

            internal Settlement(long totalGr, long releasedGr, long retainedGr)
            {
                TotalGr = totalGr;
                ReleasedGr = releasedGr;
                RetainedGr = retainedGr;
            }
        }

        // Manifest contains sets already issued. Validate the entire event stream,
        // but only returns through the settlement minute release a bond.
        public static Status Settle(CargoFit.Feature? declared,
            IReadOnlyList<(string Id, long BondGr)> issued,
            IReadOnlyList<(string Id, long Minute, long RepairGr)> returns,
            long settlementMinute, out Settlement? result)
        {
            result = null;
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return Status.Unknown;
            if (fit.Status == CargoFit.Verdict.Incompatible) return Status.Incompatible;
            if (issued == null || returns == null || settlementMinute < 0)
                return Status.InvalidData;

            var outstanding = new Dictionary<string, long>(StringComparer.Ordinal);
            long total = 0;
            foreach (var set in issued)
            {
                if (string.IsNullOrWhiteSpace(set.Id) || set.BondGr < 0 ||
                    set.BondGr > long.MaxValue - total || !outstanding.TryAdd(set.Id, set.BondGr))
                    return Status.InvalidData;
                total += set.BondGr;
            }

            long released = 0;
            long retained = total;
            foreach (var item in returns)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Minute < 0 || item.RepairGr < 0 ||
                    !outstanding.Remove(item.Id, out long bond))
                    return Status.InvalidData;
                if (item.Minute > settlementMinute) continue;

                // Each bond contributes at most once, so both balances stay in [0, total].
                long refund = bond - Math.Min(item.RepairGr, bond);
                released += refund;
                retained -= refund;
            }

            if (released + retained != total)
                throw new InvalidOperationException("Bond balance mismatch.");
            result = new Settlement(total, released, retained);
            return Status.Settled;
        }
    }
}
