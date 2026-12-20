using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KilnTileDeposit
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long DepositGrosze;

            public Crate(string id, long depositGrosze)
            {
                Id = id;
                DepositGrosze = depositGrosze;
            }
        }

        public enum ScanStatus { Accepted, Duplicate, Foreign }

        public sealed class Result
        {
            public long RefundGrosze { get; }
            public long LockedGrosze { get; }
            // One entry per scan, in input order.
            public IReadOnlyList<ScanStatus> Scans { get; }

            internal Result(long refund, long locked, ScanStatus[] scans)
            {
                RefundGrosze = refund;
                LockedGrosze = locked;
                Scans = Array.AsReadOnly(scans);
            }
        }

        // Invalid manifests throw ArgumentException, unrepresentable totals throw
        // OverflowException. A failed pallet check skips validation and has no result.
        public static (CargoFit.Verdict Verdict, Result Settlement) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Crate> issued, IReadOnlyList<string> scans)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (issued == null) throw new ArgumentNullException(nameof(issued));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var rates = new Dictionary<string, long>(StringComparer.Ordinal);
            long total = 0;
            foreach (var crate in issued)
            {
                ValidateId(crate.Id, nameof(issued));
                if (crate.DepositGrosze <= 0)
                    throw new ArgumentOutOfRangeException(nameof(issued), "Deposit must be positive.");
                rates.Add(crate.Id, crate.DepositGrosze);
                total = checked(total + crate.DepositGrosze);
            }

            var statuses = new ScanStatus[scans.Count];
            long refund = 0;
            for (int i = 0; i < scans.Count; i++)
            {
                string id = scans[i];
                ValidateId(id, nameof(scans));
                if (!rates.TryGetValue(id, out long rate))
                    statuses[i] = ScanStatus.Foreign;
                else if (rate == 0) // Only the local copy uses zero for a returned crate.
                    statuses[i] = ScanStatus.Duplicate;
                else
                {
                    statuses[i] = ScanStatus.Accepted;
                    refund = checked(refund + rate);
                    rates[id] = 0;
                }
            }

            return (verdict, new Result(refund, total - refund, statuses));
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Trim() != id)
                throw new ArgumentException("Expected a non-empty ID without surrounding whitespace.", parameter);
        }
    }
}
