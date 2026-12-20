using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SquashLoanRacketBond
    {
        public enum Status { Blocked, InvalidData, Infeasible, Settled }

        public readonly struct Settlement
        {
            public readonly long TotalGr, ReleasedGr, RetainedGr;

            internal Settlement(long total, long released, long retained)
            {
                TotalGr = total;
                ReleasedGr = released;
                RetainedGr = retained;
            }
        }

        // Manifest entries represent issues. A missing return retains the entire bond.
        // Returns must be chronological, with input order preserved within a minute.
        public static (CargoFit.Verdict Fit, Status State, Settlement? Result) Settle(
            CargoFit.Feature? declared, long cutoffMinute,
            IReadOnlyList<(string Id, long IssuedMinute, long BondGr)> manifest,
            IReadOnlyList<(string Id, long Minute, long RepairGr)> returns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.Blocked, null);

            var invalid = (fit, Status.InvalidData, (Settlement?)null);
            if (cutoffMinute < 0 || manifest == null || returns == null)
                return invalid;

            var issues = new Dictionary<string, (long Minute, long Bond)>(StringComparer.Ordinal);
            long total = 0;
            foreach (var item in manifest)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.IssuedMinute < 0 ||
                    item.BondGr < 0 || issues.ContainsKey(item.Id))
                    return invalid;

                issues.Add(item.Id, (item.IssuedMinute, item.BondGr));
                if (item.IssuedMinute > cutoffMinute) continue;
                if (item.BondGr > long.MaxValue - total) return invalid;
                total += item.BondGr;
            }

            var returned = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0, released = 0, retained = 0;
            foreach (var entry in returns)
            {
                if (entry.Minute < previous || entry.RepairGr < 0 ||
                    string.IsNullOrWhiteSpace(entry.Id) || !issues.TryGetValue(entry.Id, out var issue))
                    return invalid;

                previous = entry.Minute;
                if (entry.Minute > cutoffMinute) continue;
                if (entry.Minute < issue.Minute || !returned.Add(entry.Id))
                    return (fit, Status.Infeasible, null);

                long deduction = Math.Min(issue.Bond, entry.RepairGr);
                released += issue.Bond - deduction;
                retained += deduction;
            }

            // Each active bond contributes exactly once, so both sums fit within total.
            foreach (var issue in issues)
                if (issue.Value.Minute <= cutoffMinute && !returned.Contains(issue.Key))
                    retained += issue.Value.Bond;

            if (released != total - retained) return invalid;
            return (fit, Status.Settled, new Settlement(total, released, retained));
        }
    }
}
