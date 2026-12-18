using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookReturns
    {
        public readonly struct History
        {
            public readonly string BookstoreId, EditionId;
            public readonly long Received, Sold, Credited;

            public History(string bookstoreId, string editionId, long received, long sold, long credited)
            {
                BookstoreId = bookstoreId;
                EditionId = editionId;
                Received = received;
                Sold = sold;
                Credited = credited;
            }
        }

        public readonly struct Claim
        {
            public readonly string Id;
            public readonly long Copies;

            public Claim(string id, long copies)
            {
                Id = id;
                Copies = copies;
            }
        }

        public sealed class Result
        {
            public long Initial { get; }
            public long Remaining { get; }
            public IReadOnlyList<(string Id, long Accepted, long Rejected)> Decisions { get; }

            internal Result(long initial, long remaining, (string, long, long)[] decisions)
            {
                Initial = initial;
                Remaining = remaining;
                Decisions = Array.AsReadOnly(decisions);
            }
        }

        // All claims belong to the single bookstore and edition identified by history.
        public static (CargoFit.Verdict Status, Result Outcome) Evaluate(
            History history, IReadOnlyList<Claim> claims, CargoFit.Feature? declared)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (claims == null) throw new ArgumentNullException(nameof(claims));
            if (string.IsNullOrWhiteSpace(history.BookstoreId) ||
                string.IsNullOrWhiteSpace(history.EditionId))
                throw new ArgumentException("Bookstore and edition IDs are required.", nameof(history));
            if (history.Received < 0 || history.Sold < 0 || history.Credited < 0)
                throw new ArgumentOutOfRangeException(nameof(history));

            // Compare by subtraction so even contradictory totals cannot overflow.
            long unsold = history.Received - history.Sold;
            if (history.Credited > unsold)
                throw new ArgumentException("Sales and credits exceed receipts.", nameof(history));

            long initial = unsold - history.Credited;
            long remaining = initial;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var decisions = new (string, long, long)[claims.Count];
            for (int i = 0; i < decisions.Length; i++)
            {
                Claim claim = claims[i];
                if (string.IsNullOrWhiteSpace(claim.Id) || !ids.Add(claim.Id))
                    throw new ArgumentException("Claim IDs must be present and unique.", nameof(claims));
                if (claim.Copies <= 0) throw new ArgumentOutOfRangeException(nameof(claims));

                long accepted = Math.Min(remaining, claim.Copies);
                decisions[i] = (claim.Id, accepted, claim.Copies - accepted);
                remaining -= accepted;
            }
            return (status, new Result(initial, remaining, decisions));
        }
    }
}
