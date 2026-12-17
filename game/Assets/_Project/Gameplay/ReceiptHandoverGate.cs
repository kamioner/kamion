using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Completeness of one pallet receipt, independent of presentation and payment.</summary>
    public static class ReceiptHandoverGate
    {
        public enum Outcome { Accepted = 1, Refused, Missing }

        public enum Issue
        {
            EmptyPlan, MissingResults, InvalidPlanId, InvalidResultId, DuplicatePlanId,
            UnexpectedId, InvalidOutcome, MultipleResults, NoResult, MissingReason
        }

        public readonly struct Entry
        {
            public readonly string Id;
            public readonly Outcome Outcome;
            public readonly string Reason;

            public Entry(string id, Outcome outcome, string reason = null)
            {
                Id = id;
                Outcome = outcome;
                Reason = reason;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public IReadOnlyList<(string Id, Issue Code)> Blockers { get; }
            public bool CanSign => Fit == CargoFit.Verdict.Compatible && Blockers.Count == 0;

            internal Result(CargoFit.Verdict fit, List<(string Id, Issue Code)> blockers)
            {
                Fit = fit;
                Blockers = blockers.AsReadOnly();
            }
        }

        // One diagnostic per ID and issue, ordered by ordinal ID then issue declaration.
        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<string> plan,
            IReadOnlyList<Entry> entries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var blockers = new List<(string Id, Issue Code)>();
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, blockers);

            var planned = new HashSet<string>(StringComparer.Ordinal);
            var reported = new HashSet<string>(StringComparer.Ordinal);
            var valid = new HashSet<string>(StringComparer.Ordinal);
            var issues = new HashSet<(string Id, Issue Code)>();

            if (plan != null)
            {
                foreach (string id in plan)
                {
                    if (string.IsNullOrWhiteSpace(id))
                        issues.Add((id, Issue.InvalidPlanId));
                    else if (!planned.Add(id))
                        issues.Add((id, Issue.DuplicatePlanId));
                }
            }
            if (planned.Count == 0)
                issues.Add((null, Issue.EmptyPlan));

            if (entries == null)
                issues.Add((null, Issue.MissingResults));
            else
            {
                foreach (var entry in entries)
                {
                    string id = entry.Id;
                    if (string.IsNullOrWhiteSpace(id))
                        issues.Add((id, Issue.InvalidResultId));
                    else if (!planned.Contains(id))
                        issues.Add((id, Issue.UnexpectedId));
                    else if (!reported.Add(id))
                        issues.Add((id, Issue.MultipleResults));

                    switch (entry.Outcome)
                    {
                        case Outcome.Accepted:
                            break;
                        case Outcome.Refused:
                        case Outcome.Missing:
                            if (string.IsNullOrWhiteSpace(entry.Reason))
                                issues.Add((id, Issue.MissingReason));
                            break;
                        default:
                            issues.Add((id, Issue.InvalidOutcome));
                            continue;
                    }
                    valid.Add(id);
                }
            }

            foreach (string id in planned)
                if (!valid.Contains(id))
                    issues.Add((id, Issue.NoResult));

            blockers.AddRange(issues);
            blockers.Sort((left, right) =>
            {
                int order = StringComparer.Ordinal.Compare(left.Id, right.Id);
                return order != 0 ? order : left.Code.CompareTo(right.Code);
            });
            return new Result(fit, blockers);
        }
    }
}
