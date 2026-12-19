using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourRental
    {
        public readonly struct Issue
        {
            public readonly string ItemId;
            public readonly long IssuedAt;
            public readonly long? ReturnedAt;

            public Issue(string itemId, long issuedAt, long? returnedAt = null)
            {
                ItemId = itemId;
                IssuedAt = issuedAt;
                ReturnedAt = returnedAt;
            }
        }

        public readonly struct Charge
        {
            public readonly string ItemId;
            public readonly bool Closed;
            public readonly long Periods;
            public readonly long Grosze;

            internal Charge(string itemId, bool closed, long periods, long grosze)
            {
                ItemId = itemId;
                Closed = closed;
                Periods = periods;
                Grosze = grosze;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Charge> Charges { get; }
            public long ClosedGrosze { get; }
            public long OpenEstimateGrosze { get; }

            internal Report(List<Charge> charges, long closed, long open)
            {
                Charges = charges.AsReadOnly();
                ClosedGrosze = closed;
                OpenEstimateGrosze = open;
            }
        }

        // One issue per item in this batch, in caller order. Times are continuous simulation minutes.
        // Invalid data throws; an unsuitable or unknown vehicle yields only the CargoFit verdict.
        public static (CargoFit.Verdict Status, Report Result) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Issue> issues, long reportAt,
            long periodMinutes, long rateGrosze)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (issues == null) throw new ArgumentNullException(nameof(issues));
            if (reportAt < 0) throw new ArgumentOutOfRangeException(nameof(reportAt));
            if (periodMinutes <= 0) throw new ArgumentOutOfRangeException(nameof(periodMinutes));
            if (rateGrosze < 0) throw new ArgumentOutOfRangeException(nameof(rateGrosze));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var charges = new List<Charge>();
            long closed = 0, open = 0;
            foreach (var issue in issues)
            {
                if (string.IsNullOrWhiteSpace(issue.ItemId) || issue.ItemId.Trim() != issue.ItemId ||
                    !ids.Add(issue.ItemId))
                    throw new ArgumentException("Expected unique, nonblank, trimmed item IDs.", nameof(issues));
                if (issue.IssuedAt < 0 || issue.IssuedAt > reportAt || issue.ReturnedAt < issue.IssuedAt)
                    throw new ArgumentException("Invalid issue or return time.", nameof(issues));

                bool returned = issue.ReturnedAt <= reportAt;
                long end = returned ? issue.ReturnedAt.Value : reportAt;
                long elapsed = end - issue.IssuedAt;
                // Avoid overflow from adding periodMinutes - 1 before division.
                long periods = elapsed == 0 ? 0 : 1 + (elapsed - 1) / periodMinutes;
                checked
                {
                    long amount = periods * rateGrosze;
                    if (returned) closed += amount;
                    else open += amount;
                    charges.Add(new Charge(issue.ItemId, returned, periods, amount));
                }
            }
            return (status, new Report(charges, closed, open));
        }
    }
}
