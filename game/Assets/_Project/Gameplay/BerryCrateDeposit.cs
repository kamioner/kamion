using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryCrateDeposit
    {
        public enum Status { InvalidData, Infeasible, Settled }
        public enum Outcome { Released, Foreign, Duplicate, Late }

        public readonly struct Deposit
        {
            public readonly string CrateId;
            public readonly long PaidGrosze, PaidMinute, DeadlineMinute;

            public Deposit(string crateId, long paidGrosze, long paidMinute, long deadlineMinute)
            {
                CrateId = crateId;
                PaidGrosze = paidGrosze;
                PaidMinute = paidMinute;
                DeadlineMinute = deadlineMinute;
            }
        }

        public readonly struct Scan
        {
            public readonly string CompanyId, CrateId;
            public readonly long Minute;

            public Scan(string companyId, string crateId, long minute)
            {
                CompanyId = companyId;
                CrateId = crateId;
                Minute = minute;
            }
        }

        public sealed class Report
        {
            public long ReleasedGrosze { get; }
            public long RetainedGrosze { get; }
            public int ForeignCount { get; }
            public int DuplicateCount { get; }
            public int LateCount { get; }
            // One classification per input scan, including simultaneous scans.
            public IReadOnlyList<Outcome> Outcomes { get; }

            internal Report(long released, long retained, int foreign, int duplicate, int late, Outcome[] outcomes)
            {
                ReleasedGrosze = released;
                RetainedGrosze = retained;
                ForeignCount = foreign;
                DuplicateCount = duplicate;
                LateCount = late;
                Outcomes = Array.AsReadOnly(outcomes);
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // All deposits belong to companyId. Scans are an ordered simulation log.
        public static (CargoFit.Verdict Fit, Status? State, Report Result) Settle(
            CargoFit.Feature? declared, string companyId,
            IReadOnlyList<Deposit> deposits, IReadOnlyList<Scan> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (!ValidId(companyId) || deposits == null || scans == null)
                return (fit, Status.InvalidData, null);

            var paid = new Dictionary<string, Deposit>(StringComparer.Ordinal);
            long total = 0;
            foreach (var d in deposits)
            {
                if (!ValidId(d.CrateId) || d.PaidMinute < 0 || d.DeadlineMinute < d.PaidMinute ||
                    d.PaidGrosze <= 0 || d.PaidGrosze > long.MaxValue - total ||
                    !paid.TryAdd(d.CrateId, d))
                    return (fit, Status.InvalidData, null);
                total += d.PaidGrosze;
            }

            long previous = 0;
            foreach (var scan in scans)
            {
                if (!ValidId(scan.CompanyId) || !ValidId(scan.CrateId) || scan.Minute < previous)
                    return (fit, Status.InvalidData, null);
                previous = scan.Minute;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var outcomes = new Outcome[scans.Count];
            int foreign = 0, duplicate = 0, late = 0;
            long released = 0;
            for (int i = 0; i < scans.Count; i++)
            {
                var scan = scans[i];
                if (scan.CompanyId != companyId || !paid.TryGetValue(scan.CrateId, out var d))
                {
                    outcomes[i] = Outcome.Foreign;
                    foreign++;
                }
                else if (scan.Minute < d.PaidMinute)
                    return (fit, Status.Infeasible, null);
                else if (!seen.Add(scan.CrateId))
                {
                    outcomes[i] = Outcome.Duplicate;
                    duplicate++;
                }
                else if (scan.Minute > d.DeadlineMinute)
                {
                    outcomes[i] = Outcome.Late;
                    late++;
                }
                else
                {
                    outcomes[i] = Outcome.Released;
                    released += d.PaidGrosze; // Each positive amount contributes at most once.
                }
            }

            return (fit, Status.Settled, new Report(released, total - released, foreign, duplicate, late, outcomes));
        }
    }
}
