using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CeramicReturns
    {
        public enum Outcome { Skipped, InvalidData, NoneAccepted, Accepted }
        public enum Decision { Accepted, Open, UnknownCarton, Unconfirmed, AlreadyReturned, Expired }

        // One issue entry per globally unique carton ID.
        public readonly struct Issue
        {
            public readonly string CartonId;
            public readonly long IssuedMinute;
            public readonly bool Confirmed;
            public readonly bool Returned;

            public Issue(string cartonId, long issuedMinute, bool confirmed, bool returned = false)
            {
                CartonId = cartonId;
                IssuedMinute = issuedMinute;
                Confirmed = confirmed;
                Returned = returned;
            }
        }

        public readonly struct Attempt
        {
            public readonly string CartonId;
            public readonly bool Closed;

            public Attempt(string cartonId, bool closed)
            {
                CartonId = cartonId;
                Closed = closed;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            // Decisions follow input order. Accepted IDs can be carried into the next issue snapshot.
            public IReadOnlyList<Decision> Decisions { get; }
            public IReadOnlyList<string> AcceptedIds { get; }

            internal Result(CargoFit.Verdict fit, Outcome status,
                Decision[] decisions = null, string[] ids = null)
            {
                Fit = fit;
                Status = status;
                Decisions = Array.AsReadOnly(decisions ?? Array.Empty<Decision>());
                AcceptedIds = Array.AsReadOnly(ids ?? Array.Empty<string>());
            }
        }

        public static Result Check(CargoFit.Feature? declared, long nowMinute, long windowMinutes,
            IReadOnlyList<Issue> issues, IReadOnlyList<Attempt> attempts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);

            if (nowMinute < 0 || windowMinutes < 0 || issues == null || attempts == null)
                return new Result(fit, Outcome.InvalidData);

            var byId = new Dictionary<string, Issue>(StringComparer.Ordinal);
            foreach (var issue in issues)
            {
                if (string.IsNullOrWhiteSpace(issue.CartonId) || issue.IssuedMinute < 0 ||
                    issue.IssuedMinute > nowMinute || (issue.Returned && !issue.Confirmed) ||
                    byId.ContainsKey(issue.CartonId))
                    return new Result(fit, Outcome.InvalidData);
                byId.Add(issue.CartonId, issue);
            }

            var accepted = new HashSet<string>(StringComparer.Ordinal);
            var decisions = new Decision[attempts.Count];
            for (int i = 0; i < attempts.Count; i++)
            {
                var attempt = attempts[i];
                string id = attempt.CartonId;
                if (string.IsNullOrWhiteSpace(id))
                    return new Result(fit, Outcome.InvalidData);

                if (!attempt.Closed)
                    decisions[i] = Decision.Open;
                else if (!byId.TryGetValue(id, out var issue))
                    decisions[i] = Decision.UnknownCarton;
                else if (!issue.Confirmed)
                    decisions[i] = Decision.Unconfirmed;
                else if (issue.Returned || accepted.Contains(id))
                    decisions[i] = Decision.AlreadyReturned;
                // Validated nonnegative times make subtraction safe even at long.MaxValue.
                else if (nowMinute - issue.IssuedMinute > windowMinutes)
                    decisions[i] = Decision.Expired;
                else
                {
                    accepted.Add(id);
                    decisions[i] = Decision.Accepted;
                }
            }

            var ids = new string[accepted.Count];
            accepted.CopyTo(ids);
            Array.Sort(ids, StringComparer.Ordinal);
            return new Result(fit, ids.Length == 0 ? Outcome.NoneAccepted : Outcome.Accepted,
                decisions, ids);
        }
    }
}
