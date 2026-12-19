using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class VeloPartsCores
    {
        public enum Kind { Issue, Accepted, Rejected }

        // Input order is chronological. Zero on issue means no deposit was paid.
        public readonly struct Entry
        {
            public readonly string Id, Branch, Code;
            public readonly Kind Type;
            public readonly long Units, PaidGroszePerUnit;

            public Entry(string id, string branch, string code, Kind type, long units,
                long paidGroszePerUnit = 0)
            {
                Id = id;
                Branch = branch;
                Code = code;
                Type = type;
                Units = units;
                PaidGroszePerUnit = paidGroszePerUnit;
            }
        }

        public readonly struct Settlement
        {
            public readonly long RefundGrosze, UncoveredUnits;

            internal Settlement(long refund, long uncovered)
            {
                RefundGrosze = refund;
                UncoveredUnits = uncovered;
            }
        }

        private sealed class Deposit
        {
            public long Remaining;
            public readonly long Rate;

            public Deposit(Entry issue)
            {
                Remaining = issue.Units;
                Rate = issue.PaidGroszePerUnit;
            }
        }

        public static (CargoFit.Verdict Status, Settlement? Result) Settle(
            CargoFit.Feature? declared, IReadOnlyList<Entry> history)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (history == null) throw new ArgumentNullException(nameof(history));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var open = new Dictionary<(string Branch, string Code), Queue<Deposit>>();
            long refund = 0, uncovered = 0;
            foreach (var e in history)
            {
                if (string.IsNullOrWhiteSpace(e.Id) || string.IsNullOrWhiteSpace(e.Branch) ||
                    string.IsNullOrWhiteSpace(e.Code) || !ids.Add(e.Id))
                    throw new ArgumentException("Missing identifier or duplicate entry ID.", nameof(history));
                if (e.Units <= 0 || e.PaidGroszePerUnit < 0 ||
                    (e.Type != Kind.Issue && e.PaidGroszePerUnit != 0))
                    throw new ArgumentOutOfRangeException(nameof(history), e.Id);

                var key = (e.Branch, e.Code);
                switch (e.Type)
                {
                    case Kind.Issue:
                        if (e.PaidGroszePerUnit == 0) continue;
                        if (!open.TryGetValue(key, out var queue))
                            open.Add(key, queue = new Queue<Deposit>());
                        queue.Enqueue(new Deposit(e));
                        continue;
                    case Kind.Rejected:
                        continue;
                    case Kind.Accepted:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(history), e.Id);
                }

                long left = e.Units;
                if (open.TryGetValue(key, out var deposits))
                {
                    while (left > 0 && deposits.Count > 0)
                    {
                        var oldest = deposits.Peek();
                        long used = Math.Min(left, oldest.Remaining);
                        refund = checked(refund + used * oldest.Rate);
                        left -= used;
                        oldest.Remaining -= used;
                        if (oldest.Remaining == 0) deposits.Dequeue();
                    }
                }
                uncovered = checked(uncovered + left);
            }
            return (status, new Settlement(refund, uncovered));
        }
    }
}
