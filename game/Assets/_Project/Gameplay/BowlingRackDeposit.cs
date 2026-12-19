using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BowlingRackDeposit
    {
        public enum ActionKind { Issue, Return }
        public enum Failure { None, AlreadyIssued, NotIssued }

        public readonly struct Issue
        {
            public readonly string Id;
            public readonly long DepositGr;

            public Issue(string id, long depositGr)
            {
                Id = id;
                DepositGr = depositGr;
            }
        }

        public readonly struct Movement
        {
            public readonly string Id;
            public readonly ActionKind Kind;
            // Current tariff is optional on return and never changes the refund.
            public readonly long RateGr;

            public Movement(string id, ActionKind kind, long rateGr = 0)
            {
                Id = id;
                Kind = kind;
                RateGr = rateGr;
            }
        }

        public sealed class Settlement
        {
            public long RefundGr { get; }
            public long OpenBalanceGr { get; }
            public IReadOnlyList<Issue> Open { get; }
            public IReadOnlyList<Issue> Returns { get; }

            internal Settlement(long refund, long balance, List<Issue> open, List<Issue> returns)
            {
                RefundGr = refund;
                OpenBalanceGr = balance;
                Open = open.AsReadOnly();
                Returns = returns.AsReadOnly();
            }
        }

        // Invalid data throws. A valid but impossible sequence fails atomically.
        public static (CargoFit.Verdict Status, Failure Failure, Settlement Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<Issue> opening, IReadOnlyList<Movement> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Failure.None, null);

            if (opening == null) throw new ArgumentNullException(nameof(opening));
            if (events == null) throw new ArgumentNullException(nameof(events));

            var open = new SortedDictionary<string, Issue>(StringComparer.Ordinal);
            long balance = 0;
            foreach (var issue in opening)
            {
                Validate(issue.Id, issue.DepositGr, nameof(opening));
                open.Add(issue.Id, issue);
                balance = checked(balance + issue.DepositGr);
            }

            foreach (var item in events)
            {
                if (item.Kind != ActionKind.Issue && item.Kind != ActionKind.Return)
                    throw new ArgumentOutOfRangeException(nameof(events));
                Validate(item.Id, item.RateGr, nameof(events));
            }

            var returns = new List<Issue>();
            long refund = 0;
            foreach (var item in events)
            {
                if (item.Kind == ActionKind.Issue)
                {
                    if (open.ContainsKey(item.Id))
                        return (fit.Status, Failure.AlreadyIssued, null);
                    open.Add(item.Id, new Issue(item.Id, item.RateGr));
                    balance = checked(balance + item.RateGr);
                }
                else
                {
                    if (!open.TryGetValue(item.Id, out var issued))
                        return (fit.Status, Failure.NotIssued, null);
                    open.Remove(item.Id);
                    returns.Add(issued);
                    balance -= issued.DepositGr;
                    refund = checked(refund + issued.DepositGr);
                }
            }

            return (fit.Status, Failure.None,
                new Settlement(refund, balance, new List<Issue>(open.Values), returns));
        }

        private static void Validate(string id, long amount, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Missing rack ID", parameter);
            if (amount < 0) throw new ArgumentOutOfRangeException(parameter);
        }
    }
}
