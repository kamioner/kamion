using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LaneCoreCredit
    {
        public enum Outcome { InvalidData, Complete, Infeasible }
        public enum Decision { Credited, ForeignCompany, UnknownExchange, AlreadyCredited, WrongType, Late }

        public readonly struct Exchange
        {
            public readonly string Id, DriveType;
            public readonly long DeadlineMinute, DepositGrosze;

            public Exchange(string id, string driveType, long deadlineMinute, long depositGrosze)
            {
                Id = id;
                DriveType = driveType;
                DeadlineMinute = deadlineMinute;
                DepositGrosze = depositGrosze;
            }
        }

        public readonly struct Receipt
        {
            public readonly string CompanyId, ExchangeId, DriveType;
            public readonly long AcceptedMinute;

            public Receipt(string companyId, string exchangeId, string driveType, long acceptedMinute)
            {
                CompanyId = companyId;
                ExchangeId = exchangeId;
                DriveType = driveType;
                AcceptedMinute = acceptedMinute;
            }
        }

        public sealed class Result
        {
            public Outcome Status { get; }
            public long? CreditGrosze { get; }
            public IReadOnlyList<Decision> Decisions { get; }
            public IReadOnlyList<string> OutstandingIds { get; }

            internal Result() { Status = Outcome.InvalidData; }

            internal Result(long credit, List<Decision> decisions, List<string> outstanding)
            {
                Status = decisions.Exists(d => d != Decision.Credited)
                    ? Outcome.Infeasible : Outcome.Complete;
                CreditGrosze = credit;
                Decisions = decisions.AsReadOnly();
                OutstandingIds = outstanding.AsReadOnly();
            }
        }

        // Issued exchanges belong to companyId. Replay the full receipt log in input order.
        // Rejections affect only that attempt. Malformed data invalidates the entire settlement.
        public static (CargoFit.Verdict Fit, Result Settlement) Settle(
            CargoFit.Feature? declared, string companyId,
            IReadOnlyList<Exchange> issued, IReadOnlyList<Receipt> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);
            if (Missing(companyId) || issued == null || receipts == null) return (fit, new Result());

            var byId = new Dictionary<string, Exchange>(StringComparer.Ordinal);
            foreach (var item in issued)
            {
                if (Missing(item.Id) || Missing(item.DriveType) || item.DeadlineMinute < 0 ||
                    item.DepositGrosze < 0 || !byId.TryAdd(item.Id, item))
                    return (fit, new Result());
            }

            var credited = new HashSet<string>(StringComparer.Ordinal);
            var decisions = new List<Decision>();
            long total = 0;
            foreach (var receipt in receipts)
            {
                if (Missing(receipt.CompanyId) || Missing(receipt.ExchangeId) ||
                    Missing(receipt.DriveType) || receipt.AcceptedMinute < 0)
                    return (fit, new Result());

                Decision decision;
                if (receipt.CompanyId != companyId) decision = Decision.ForeignCompany;
                else if (!byId.TryGetValue(receipt.ExchangeId, out var item)) decision = Decision.UnknownExchange;
                else if (credited.Contains(item.Id)) decision = Decision.AlreadyCredited;
                else if (receipt.DriveType != item.DriveType) decision = Decision.WrongType;
                else if (receipt.AcceptedMinute > item.DeadlineMinute) decision = Decision.Late;
                else
                {
                    if (item.DepositGrosze > long.MaxValue - total) return (fit, new Result());
                    total += item.DepositGrosze;
                    credited.Add(item.Id);
                    decision = Decision.Credited;
                }
                decisions.Add(decision);
            }

            var outstanding = new List<string>();
            foreach (var id in byId.Keys)
                if (!credited.Contains(id)) outstanding.Add(id);
            outstanding.Sort(StringComparer.Ordinal);
            return (fit, new Result(total, decisions, outstanding));
        }

        private static bool Missing(string id) => string.IsNullOrWhiteSpace(id);
    }
}
