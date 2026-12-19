using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9615: deposit settlement for issued equipment cases. Amounts are in grosze.
    // A damage deduction is capped at the case's deposit; a missing case forfeits
    // the whole deposit. Issued cases absent from the final return protocol count as missing.
    public static class ShuttleCaseBond
    {
        public enum Outcome { FitBlocked, InvalidData, Settled }
        public enum State { Refunded, PartiallyWithheld, Withheld }

        public readonly struct Issue
        {
            public readonly string Id;
            public readonly long DepositGrosz;

            public Issue(string id, long depositGrosz)
            {
                Id = id;
                DepositGrosz = depositGrosz;
            }
        }

        public readonly struct Return
        {
            public readonly string Id;
            public readonly bool Missing;
            public readonly long DamageGrosz;

            public Return(string id, bool missing, long damageGrosz)
            {
                Id = id;
                Missing = missing;
                DamageGrosz = damageGrosz;
            }
        }

        public readonly struct Row
        {
            public readonly string Id;
            public readonly long DepositGrosz;
            public readonly long RefundGrosz;
            public readonly long WithheldGrosz;
            public readonly State Status;

            internal Row(string id, long deposit, long refund, long withheld, State status)
            {
                Id = id;
                DepositGrosz = deposit;
                RefundGrosz = refund;
                WithheldGrosz = withheld;
                Status = status;
            }
        }

        public sealed class Settlement
        {
            public readonly IReadOnlyList<Row> Rows;
            public readonly long RefundedGrosz;
            public readonly long WithheldGrosz;

            internal Settlement(List<Row> rows, long refunded, long withheld)
            {
                Rows = rows.AsReadOnly();
                RefundedGrosz = refunded;
                WithheldGrosz = withheld;
            }
        }

        // Returns are an ordered event stream; rows follow that order, then unlisted
        // issued cases by ordinal ID. A non-compatible declaration returns no result.
        public static (CargoFit.Verdict Fit, Outcome Status, Settlement Result) Settle(
            CargoFit.Feature? declared,
            IReadOnlyList<Issue> issued,
            IReadOnlyList<Return> returns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.FitBlocked, null);

            if (issued == null || returns == null)
                return (fit, Outcome.InvalidData, null);

            var deposits = new SortedDictionary<string, long>(StringComparer.Ordinal);
            long issuedTotal = 0;
            foreach (var issue in issued)
            {
                if (string.IsNullOrWhiteSpace(issue.Id) || deposits.ContainsKey(issue.Id) ||
                    issue.DepositGrosz < 0 || issue.DepositGrosz > long.MaxValue - issuedTotal)
                    return (fit, Outcome.InvalidData, null);

                deposits.Add(issue.Id, issue.DepositGrosz);
                issuedTotal += issue.DepositGrosz;
            }

            var rows = new List<Row>(deposits.Count);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            long refunded = 0, withheld = 0;
            foreach (var ret in returns)
            {
                if (string.IsNullOrWhiteSpace(ret.Id) || !seen.Add(ret.Id) ||
                    !deposits.TryGetValue(ret.Id, out long deposit) || ret.DamageGrosz < 0)
                    return (fit, Outcome.InvalidData, null);

                long charge = ret.Missing ? deposit : Math.Min(ret.DamageGrosz, deposit);
                long refund = deposit - charge;
                if (refund > long.MaxValue - refunded || charge > long.MaxValue - withheld)
                    return (fit, Outcome.InvalidData, null);

                refunded += refund;
                withheld += charge;
                rows.Add(new Row(ret.Id, deposit, refund, charge, StateOf(charge, deposit)));
                deposits.Remove(ret.Id);
            }

            // Issued but never listed in the final protocol: missing, full deposit withheld.
            foreach (var remaining in deposits)
            {
                if (remaining.Value > long.MaxValue - withheld)
                    return (fit, Outcome.InvalidData, null);

                withheld += remaining.Value;
                rows.Add(new Row(remaining.Key, remaining.Value, 0, remaining.Value, StateOf(remaining.Value, remaining.Value)));
            }

            return (fit, Outcome.Settled, new Settlement(rows, refunded, withheld));
        }

        private static State StateOf(long charge, long deposit)
        {
            if (charge == 0) return State.Refunded;
            if (charge == deposit) return State.Withheld;
            return State.PartiallyWithheld;
        }
    }
}
