using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialLoan
    {
        public enum Kind { Issue, Return }
        public enum Failure { None, InvalidData, AlreadyIssued, NoOpenLoan, Overflow }

        public readonly struct Entry
        {
            public readonly string Id, Stand;
            public readonly Kind Action;
            public readonly long Minute, DueMinute, DailyGrosze;

            public Entry(string id, string stand, Kind action, long minute,
                long dueMinute = 0, long dailyGrosze = 0)
            {
                Id = id;
                Stand = stand;
                Action = action;
                Minute = minute;
                DueMinute = dueMinute;
                DailyGrosze = dailyGrosze;
            }

            internal bool Valid =>
                !string.IsNullOrWhiteSpace(Id) && !string.IsNullOrWhiteSpace(Stand) &&
                Minute >= 0 && (Action == Kind.Issue
                    ? DueMinute >= Minute && DailyGrosze >= 0
                    : Action == Kind.Return && DueMinute == 0 && DailyGrosze == 0);
        }

        public readonly struct Loan
        {
            public readonly Entry Issue;
            public readonly Entry? Returned;
            public readonly long LateDays, FeeGrosze;

            internal Loan(Entry issue, Entry? returned, long asOf)
            {
                Issue = issue;
                Returned = returned;
                long late = (returned?.Minute ?? asOf) - issue.DueMinute;
                LateDays = late <= 0 ? 0 : 1 + (late - 1) / (24 * 60);
                FeeGrosze = checked(LateDays * issue.DailyGrosze);
            }
        }

        public sealed class Statement
        {
            public IReadOnlyList<Loan> Loans { get; }
            public long DueGrosze { get; }
            public long ForecastGrosze { get; }

            internal Statement(Loan[] loans)
            {
                Loans = Array.AsReadOnly(loans);
                foreach (var loan in loans)
                {
                    if (loan.Returned.HasValue)
                        DueGrosze = checked(DueGrosze + loan.FeeGrosze);
                    else
                        ForecastGrosze = checked(ForecastGrosze + loan.FeeGrosze);
                }
            }
        }

        // Validate the full input, then replay through asOf inclusive. Loans follow issue order.
        public static (CargoFit.Verdict Fit, Failure Error, Statement Result) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Entry> entries, long asOf)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Failure.None, null);
            if (entries == null || asOf < 0) return (fit, Failure.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<Entry>();
            foreach (var e in entries)
            {
                if (!e.Valid || !ids.Add(e.Id)) return (fit, Failure.InvalidData, null);
                if (e.Minute <= asOf) events.Add(e);
            }
            events.Sort((a, b) => a.Minute != b.Minute
                ? a.Minute.CompareTo(b.Minute) : string.CompareOrdinal(a.Id, b.Id));

            var open = new Dictionary<string, int>(StringComparer.Ordinal);
            var issues = new List<Entry>();
            var returns = new Dictionary<int, Entry>();
            foreach (var e in events)
            {
                if (e.Action == Kind.Issue)
                {
                    if (open.ContainsKey(e.Stand)) return (fit, Failure.AlreadyIssued, null);
                    open.Add(e.Stand, issues.Count);
                    issues.Add(e);
                }
                else
                {
                    if (!open.TryGetValue(e.Stand, out int index)) return (fit, Failure.NoOpenLoan, null);
                    returns.Add(index, e);
                    open.Remove(e.Stand);
                }
            }

            try
            {
                var loans = new Loan[issues.Count];
                for (int i = 0; i < loans.Length; i++)
                {
                    Entry? returned = returns.TryGetValue(i, out var e) ? e : (Entry?)null;
                    loans[i] = new Loan(issues[i], returned, asOf);
                }
                return (fit, Failure.None, new Statement(loans));
            }
            catch (OverflowException)
            {
                return (fit, Failure.Overflow, null);
            }
        }
    }
}
