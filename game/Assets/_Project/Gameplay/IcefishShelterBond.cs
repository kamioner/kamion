using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishShelterBond
    {
        public enum Status { Unknown, Incompatible, InvalidData, Settled }

        public readonly struct Settlement
        {
            public readonly long TotalGr, ReleasedGr, RetainedGr;

            internal Settlement(long total, long released, long retained)
            {
                TotalGr = total;
                ReleasedGr = released;
                RetainedGr = retained;
            }
        }

        // Manifest contains only issued shelters. A missing return holds the full bond.
        public static (Status State, Settlement? Result) Settle(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, long BondGr)> issued,
            IReadOnlyList<(string Id, long Minute, long RepairGr)> returns,
            long cutoffMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (issued == null || returns == null || cutoffMinute < 0)
                return (Status.InvalidData, null);

            var outstanding = new Dictionary<string, long>(StringComparer.Ordinal);
            long total = 0;
            foreach (var item in issued)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.BondGr < 0 ||
                    outstanding.ContainsKey(item.Id) || item.BondGr > long.MaxValue - total)
                    return (Status.InvalidData, null);

                outstanding.Add(item.Id, item.BondGr);
                total += item.BondGr;
            }

            // Each bond contributes at most once, so both sums are bounded by total.
            long released = 0, retained = 0;
            foreach (var item in returns)
            {
                if (item.Minute > cutoffMinute) continue;
                if (item.Minute < 0 || item.RepairGr < 0 || string.IsNullOrWhiteSpace(item.Id) ||
                    !outstanding.TryGetValue(item.Id, out long bond))
                    return (Status.InvalidData, null);

                outstanding.Remove(item.Id);
                long deduction = Math.Min(bond, item.RepairGr);
                retained += deduction;
                released += bond - deduction;
            }

            foreach (long bond in outstanding.Values) retained += bond;
            if (retained != total - released)
                throw new InvalidOperationException("Shelter bond balance mismatch.");

            return (Status.Settled, new Settlement(total, released, retained));
        }
    }
}
