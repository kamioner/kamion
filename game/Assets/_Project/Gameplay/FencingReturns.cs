using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FencingReturns
    {
        public readonly struct Stand
        {
            public readonly string Id;
            public readonly long DepositGr;

            public Stand(string id, long depositGr)
            {
                Id = id;
                DepositGr = depositGr;
            }
        }

        public sealed class Report
        {
            public long RefundGr { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<string> Duplicates { get; }

            internal Report(long refundGr, List<string> missing, List<string> foreign, List<string> duplicates)
            {
                RefundGr = refundGr;
                Missing = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Duplicates = duplicates.AsReadOnly();
            }
        }

        // Every valid manifest can be reconciled, even with no matching scans.
        public static (CargoFit.Verdict Status, Report Result) Reconcile(
            CargoFit.Feature? declared, IReadOnlyList<Stand> issued, IReadOnlyList<string> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (issued == null) throw new ArgumentNullException(nameof(issued));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var outstanding = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var stand in issued)
            {
                if (string.IsNullOrWhiteSpace(stand.Id) || stand.DepositGr < 0)
                    throw new ArgumentException("Invalid stand ID or deposit.", nameof(issued));
                outstanding.Add(stand.Id, stand.DepositGr);
            }

            // First scan determines ownership, second scan records the duplicate once.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var repeated = new HashSet<string>(StringComparer.Ordinal);
            var foreign = new List<string>();
            var duplicates = new List<string>();
            long refund = 0;
            foreach (var id in scans)
            {
                if (string.IsNullOrWhiteSpace(id))
                    throw new ArgumentException("Invalid scan ID.", nameof(scans));
                if (!seen.Add(id))
                {
                    if (repeated.Add(id)) duplicates.Add(id);
                    continue;
                }

                if (outstanding.TryGetValue(id, out long deposit))
                {
                    refund = checked(refund + deposit);
                    outstanding.Remove(id);
                }
                else foreign.Add(id);
            }

            var missing = new List<string>(outstanding.Keys);
            missing.Sort(StringComparer.Ordinal);
            return (fit.Status, new Report(refund, missing, foreign, duplicates));
        }
    }
}
