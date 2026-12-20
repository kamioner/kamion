using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DartsBoardBond
    {
        public enum Status { BlockedByCargoFit, InvalidData, Settled }

        public readonly struct Settlement
        {
            public readonly long TotalGr, ReleasedGr, RetainedGr;

            internal Settlement(long totalGr, long releasedGr, long retainedGr)
            {
                TotalGr = totalGr;
                ReleasedGr = releasedGr;
                RetainedGr = retainedGr;
            }
        }

        // Manifest contains already issued boards. Validate the entire log, but
        // only returns through settlementMinute can release a deposit.
        public static (CargoFit.Verdict Fit, Status State, Settlement? Result) Settle(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, long BondGr)> manifest,
            IReadOnlyList<(string Id, long Minute, long DamageGr)> returns,
            long settlementMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.BlockedByCargoFit, null);

            var invalid = (fit, Status.InvalidData, (Settlement?)null);
            if (manifest == null || returns == null || settlementMinute < 0)
                return invalid;

            var bonds = new Dictionary<string, long>(StringComparer.Ordinal);
            long total = 0;
            foreach (var board in manifest)
            {
                if (string.IsNullOrWhiteSpace(board.Id) || board.BondGr < 0 ||
                    board.BondGr > long.MaxValue - total || !bonds.TryAdd(board.Id, board.BondGr))
                    return invalid;
                total += board.BondGr;
            }

            long released = 0;
            long retained = total;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in returns)
            {
                if (item.Id == null || item.Minute < 0 || item.DamageGr < 0 ||
                    !bonds.TryGetValue(item.Id, out long bond) || !seen.Add(item.Id))
                    return invalid;
                if (item.Minute > settlementMinute)
                    continue;

                long refund = bond - Math.Min(item.DamageGr, bond);
                released = checked(released + refund);
                retained = checked(retained - refund);
            }

            if (retained < 0 || checked(released + retained) != total)
                throw new InvalidOperationException("Board deposits do not balance.");

            return (fit, Status.Settled, new Settlement(total, released, retained));
        }
    }
}
