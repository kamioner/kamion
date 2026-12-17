using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReceiptRecountVote
    {
        public enum Decision { NeedSecond, Agreement, NeedThird, Majority, Disputed, DuplicateController }

        public readonly struct Vote
        {
            public readonly string ControllerId;
            public readonly long Count;

            public Vote(string controllerId, long count)
            {
                ControllerId = controllerId;
                Count = count;
            }
        }

        public readonly struct Result
        {
            public readonly string ItemId;
            public readonly Decision Status;
            public readonly long? AcceptedCount;

            internal Result(string itemId, Decision status, long? acceptedCount = null)
            {
                ItemId = itemId;
                Status = status;
                AcceptedCount = acceptedCount;
            }
        }

        // One delivery. Votes within an item are in recount order.
        public static (CargoFit.Verdict Fit, IReadOnlyList<Result> Items) Evaluate(
            CargoFit.Feature? declared, long maxCount,
            IReadOnlyList<(string ItemId, IReadOnlyList<Vote> Votes)> items)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Array.Empty<Result>());
            if (maxCount < 0) throw new ArgumentOutOfRangeException(nameof(maxCount));
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (items.Count == 0) throw new ArgumentException("Empty delivery.", nameof(items));

            var results = new SortedDictionary<string, Result>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.ItemId) || results.ContainsKey(item.ItemId))
                    throw new ArgumentException("Missing or repeated item ID.", nameof(items));
                results.Add(item.ItemId, Decide(item.ItemId, item.Votes, maxCount));
            }
            return (fit, new List<Result>(results.Values).AsReadOnly());
        }

        private static Result Decide(string id, IReadOnlyList<Vote> votes, long maxCount)
        {
            if (votes == null || votes.Count < 1 || votes.Count > 3)
                throw new ArgumentException("Expected one to three votes.", nameof(votes));

            var controllers = new HashSet<string>(StringComparer.Ordinal);
            foreach (var vote in votes)
            {
                if (string.IsNullOrWhiteSpace(vote.ControllerId))
                    throw new ArgumentException("Missing controller ID.", nameof(votes));
                if (vote.Count < 0 || vote.Count > maxCount)
                    throw new ArgumentOutOfRangeException(nameof(votes));
                controllers.Add(vote.ControllerId);
            }
            if (controllers.Count != votes.Count) return new Result(id, Decision.DuplicateController);
            if (votes.Count == 1) return new Result(id, Decision.NeedSecond);

            long first = votes[0].Count;
            long second = votes[1].Count;
            if (first == second) return new Result(id, Decision.Agreement, first);
            if (votes.Count == 2) return new Result(id, Decision.NeedThird);

            long third = votes[2].Count;
            return third == first || third == second
                ? new Result(id, Decision.Majority, third)
                : new Result(id, Decision.Disputed);
        }
    }
}
