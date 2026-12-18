using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiaryDeposit
    {
        public readonly struct Issue
        {
            public readonly string DrumId, ApiaryId;
            public readonly long Minute, RateGrosz;

            public Issue(string drumId, string apiaryId, long minute, long rateGrosz)
            {
                DrumId = drumId;
                ApiaryId = apiaryId;
                Minute = minute;
                RateGrosz = rateGrosz;
            }
        }

        public readonly struct Return
        {
            public readonly string DrumId;
            public readonly long Minute;

            public Return(string drumId, long minute)
            {
                DrumId = drumId;
                Minute = minute;
            }
        }

        public readonly struct Balance
        {
            public readonly string ApiaryId;
            public readonly long ReleasedGrosz, RemainingGrosz;

            internal Balance(string apiaryId, long released, long remaining)
            {
                ApiaryId = apiaryId;
                ReleasedGrosz = released;
                RemainingGrosz = remaining;
            }
        }

        public enum Outcome { Skipped, InvalidData, NoMatch, Settled }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly IReadOnlyList<Balance> Balances;

            internal Result(CargoFit.Verdict fit, Outcome status, IReadOnlyList<Balance> balances = null)
            {
                Fit = fit;
                Status = status;
                Balances = balances ?? Array.Empty<Balance>();
            }
        }

        // Snapshot of open issues: one per drum. Input order has no significance.
        public static Result Settle(CargoFit.Feature? declared, IReadOnlyList<Issue> issues,
            IReadOnlyList<Return> returns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (issues == null || returns == null) return invalid;

            var open = new Dictionary<string, Issue>(StringComparer.Ordinal);
            foreach (var issue in issues)
            {
                if (string.IsNullOrWhiteSpace(issue.DrumId) || string.IsNullOrWhiteSpace(issue.ApiaryId)
                    || issue.Minute < 0 || issue.RateGrosz < 0 || open.ContainsKey(issue.DrumId))
                    return invalid;
                open.Add(issue.DrumId, issue);
            }

            foreach (var receipt in returns)
            {
                if (string.IsNullOrWhiteSpace(receipt.DrumId) || receipt.Minute < 0)
                    return invalid;
                if (open.TryGetValue(receipt.DrumId, out var issue) && receipt.Minute >= issue.Minute)
                    open.Remove(receipt.DrumId);
            }

            var totals = new SortedDictionary<string, Balance>(StringComparer.Ordinal);
            foreach (var issue in issues)
            {
                totals.TryGetValue(issue.ApiaryId, out var previous);
                long released = previous.ReleasedGrosz;
                long remaining = previous.RemainingGrosz;
                if (issue.RateGrosz > long.MaxValue - released - remaining) return invalid;
                if (open.ContainsKey(issue.DrumId)) remaining += issue.RateGrosz;
                else released += issue.RateGrosz;
                totals[issue.ApiaryId] = new Balance(issue.ApiaryId, released, remaining);
            }

            var status = open.Count == issues.Count ? Outcome.NoMatch : Outcome.Settled;
            return new Result(fit, status, new List<Balance>(totals.Values).AsReadOnly());
        }
    }
}
