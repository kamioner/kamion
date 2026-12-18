using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RinkRent
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Ready }

        public readonly struct Issue
        {
            public readonly string Id;
            public readonly long IssuedMinute, DueMinute;

            public Issue(string id, long issuedMinute, long dueMinute)
            {
                Id = id;
                IssuedMinute = issuedMinute;
                DueMinute = dueMinute;
            }
        }

        public readonly struct Return
        {
            public readonly string Id;
            public readonly long Minute;

            public Return(string id, long minute)
            {
                Id = id;
                Minute = minute;
            }
        }

        public readonly struct Charge
        {
            public readonly Return Event;
            public readonly long Periods, FeeGrosz;

            internal Charge(Return item, long periods, long feeGrosz)
            {
                Event = item;
                Periods = periods;
                FeeGrosz = feeGrosz;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Charge> Charges { get; }
            public IReadOnlyList<string> OutstandingIds { get; }
            public long TotalGrosz { get; }

            internal Plan(List<Charge> charges, List<string> outstanding, long total)
            {
                Charges = charges.AsReadOnly();
                OutstandingIds = outstanding.AsReadOnly();
                TotalGrosz = total;
            }
        }

        public static (Status Status, Plan Plan) Calculate(CargoFit.Feature? declared,
            IReadOnlyList<Issue> issues, IReadOnlyList<Return> returns,
            long graceMinutes, long periodMinutes, long rateGrosz, long capGrosz)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (issues == null || returns == null || graceMinutes < 0 || periodMinutes <= 0 ||
                rateGrosz < 0 || capGrosz < 0)
                return (Status.InvalidData, null);

            var open = new Dictionary<string, Issue>(StringComparer.Ordinal);
            foreach (var issue in issues)
            {
                if (string.IsNullOrWhiteSpace(issue.Id) || issue.IssuedMinute < 0 ||
                    issue.DueMinute < issue.IssuedMinute || issue.DueMinute > long.MaxValue - graceMinutes ||
                    !open.TryAdd(issue.Id, issue))
                    return (Status.InvalidData, null);
            }

            foreach (var item in returns)
                if (string.IsNullOrWhiteSpace(item.Id) || item.Minute < 0)
                    return (Status.InvalidData, null);

            var charges = new List<Charge>();
            long total = 0;
            foreach (var item in returns)
            {
                if (!open.TryGetValue(item.Id, out var issue) || item.Minute < issue.IssuedMinute)
                    return (Status.Infeasible, null);

                open.Remove(item.Id);
                long late = item.Minute - (issue.DueMinute + graceMinutes);
                long periods = late <= 0 ? 0 : 1 + (late - 1) / periodMinutes;
                // Apply the cap before multiplying so even an uncapped product beyond Int64 is safe.
                long fee = periods > 0 && rateGrosz > capGrosz / periods
                    ? capGrosz : periods * rateGrosz;
                if (total > long.MaxValue - fee) return (Status.InvalidData, null);
                total += fee;
                charges.Add(new Charge(item, periods, fee));
            }

            var outstanding = new List<string>(open.Keys);
            outstanding.Sort(StringComparer.Ordinal);
            return (Status.Ready, new Plan(charges, outstanding, total));
        }
    }
}
