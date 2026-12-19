using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // One issue per rack per course. All amounts are PLN grosze.
    public static class PaneRescueDeposit
    {
        public readonly struct Issue
        {
            public readonly string RackId;
            public readonly long ChargedGr;

            public Issue(string rackId, long chargedGr)
            {
                RackId = rackId;
                ChargedGr = chargedGr;
            }
        }

        public enum Outcome { Refunded, Duplicate, Foreign }

        public readonly struct Receipt
        {
            public readonly string RackId;
            public readonly Outcome Status;
            public readonly long RefundGr;

            internal Receipt(string rackId, Outcome status, long refundGr)
            {
                RackId = rackId;
                Status = status;
                RefundGr = refundGr;
            }
        }

        public sealed class Settlement
        {
            // Includes anomalies in their original positions.
            public readonly IReadOnlyList<Receipt> Returns;
            public readonly long RefundedGr;
            public readonly long RetainedGr;

            internal Settlement(List<Receipt> returns, long refunded, long retained)
            {
                Returns = returns.AsReadOnly();
                RefundedGr = refunded;
                RetainedGr = retained;
            }
        }

        // A blocked course has no settlement. Malformed input and overflow throw.
        // The current tariff is deliberately absent: only the issue fixes the refund.
        public static (CargoFit.Verdict Verdict, Settlement Result) Settle(
            CargoFit.Feature? declared, IReadOnlyList<Issue> issues, IReadOnlyList<string> returns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (issues == null) throw new ArgumentNullException(nameof(issues));
            if (returns == null) throw new ArgumentNullException(nameof(returns));

            var charges = new Dictionary<string, long>(StringComparer.Ordinal);
            long total = 0;
            foreach (var issue in issues)
            {
                ValidateId(issue.RackId, nameof(issues));
                if (issue.ChargedGr < 0)
                    throw new ArgumentOutOfRangeException(nameof(issues), "Negative deposit.");
                charges.Add(issue.RackId, issue.ChargedGr);
                total = checked(total + issue.ChargedGr);
            }

            var receipts = new List<Receipt>(returns.Count);
            var returned = new HashSet<string>(StringComparer.Ordinal);
            long refunded = 0;
            foreach (string id in returns)
            {
                ValidateId(id, nameof(returns));
                if (!charges.TryGetValue(id, out long amount))
                    receipts.Add(new Receipt(id, Outcome.Foreign, 0));
                else if (!returned.Add(id))
                    receipts.Add(new Receipt(id, Outcome.Duplicate, 0));
                else
                {
                    refunded = checked(refunded + amount);
                    receipts.Add(new Receipt(id, Outcome.Refunded, amount));
                }
            }

            return (fit.Status, new Settlement(receipts, refunded, total - refunded));
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank, trimmed rack ID.", parameter);
        }
    }
}
