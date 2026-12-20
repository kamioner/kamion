using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BilliardCaseDeposit
    {
        public readonly struct Issue
        {
            public readonly string CaseId;
            public readonly string ClubId;
            public readonly long DepositGrosze;

            public Issue(string caseId, string clubId, long depositGrosze)
            {
                CaseId = caseId;
                ClubId = clubId;
                DepositGrosze = depositGrosze;
            }
        }

        public sealed class Club
        {
            public string ClubId { get; }
            public long IssuedGrosze { get; internal set; }
            public long RefundedGrosze { get; internal set; }
            public long RetainedGrosze => IssuedGrosze - RefundedGrosze;

            internal Club(string id) => ClubId = id;
        }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public IReadOnlyList<Club> Clubs { get; }
            public IReadOnlyList<string> ForeignIds { get; }
            public IReadOnlyList<string> DuplicateIds { get; }
            public long IssuedGrosze { get; }
            public long RefundedGrosze { get; }
            public long RetainedGrosze => IssuedGrosze - RefundedGrosze;

            internal Result(CargoFit.Verdict verdict, List<Club> clubs, List<string> foreign,
                List<string> duplicates, long issued, long refunded)
            {
                Verdict = verdict;
                Clubs = clubs.AsReadOnly();
                ForeignIds = foreign.AsReadOnly();
                DuplicateIds = duplicates.AsReadOnly();
                IssuedGrosze = issued;
                RefundedGrosze = refunded;
            }
        }

        // Clubs follow first issue order. Each scan after the first is a duplicate,
        // including repeated foreign IDs. Only the first known scan earns a refund.
        public static Result Settle(CargoFit.Feature? declared, IReadOnlyList<Issue> issues,
            IReadOnlyList<string> scans)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var clubs = new List<Club>();
            var foreign = new List<string>();
            var duplicates = new List<string>();
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, clubs, foreign, duplicates, 0, 0);

            if (issues == null) throw new ArgumentNullException(nameof(issues));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var byClub = new Dictionary<string, Club>(StringComparer.Ordinal);
            var byCase = new Dictionary<string, Issue>(StringComparer.Ordinal);
            long issued = 0;
            foreach (var issue in issues)
            {
                if (string.IsNullOrWhiteSpace(issue.CaseId) || string.IsNullOrWhiteSpace(issue.ClubId))
                    throw new ArgumentException("Case and club IDs are required.", nameof(issues));
                if (issue.DepositGrosze < 0)
                    throw new ArgumentOutOfRangeException(nameof(issues), "Negative deposit.");
                if (!byCase.TryAdd(issue.CaseId, issue))
                    throw new ArgumentException("Duplicate case ID.", nameof(issues));

                if (!byClub.TryGetValue(issue.ClubId, out var club))
                {
                    club = new Club(issue.ClubId);
                    byClub.Add(issue.ClubId, club);
                    clubs.Add(club);
                }
                checked
                {
                    issued += issue.DepositGrosze;
                    club.IssuedGrosze += issue.DepositGrosze;
                }
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            long refunded = 0;
            foreach (var id in scans)
            {
                if (string.IsNullOrWhiteSpace(id))
                    throw new ArgumentException("Scan ID is required.", nameof(scans));
                if (!seen.Add(id)) duplicates.Add(id);
                else if (!byCase.TryGetValue(id, out var issue)) foreign.Add(id);
                else
                {
                    checked
                    {
                        byClub[issue.ClubId].RefundedGrosze += issue.DepositGrosze;
                        refunded += issue.DepositGrosze;
                    }
                }
            }
            return new Result(verdict, clubs, foreign, duplicates, issued, refunded);
        }
    }
}
