using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class CrateReceiptReplay
    {
        public readonly struct Receipt
        {
            public readonly string Issuer, Number;
            public readonly long Second;
            public readonly IReadOnlyList<(string Type, long Count)> Rows;

            public Receipt(string issuer, string number, long second, params (string Type, long Count)[] rows)
            {
                Issuer = issuer;
                Number = number;
                Second = second;
                Rows = rows;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Status { get; }
            public IReadOnlyList<(string Issuer, string Number)> Conflicts { get; }
            public IReadOnlyList<(string Type, long Count)> Totals { get; }
            public long Grosze { get; }
            public int Accepted { get; }

            internal Result(CargoFit.Verdict status, List<(string, string)> conflicts,
                List<(string, long)> totals, long grosze, int accepted)
            {
                Status = status;
                Conflicts = conflicts.AsReadOnly();
                Totals = totals.AsReadOnly();
                Grosze = grosze;
                Accepted = accepted;
            }
        }

        // One replay covers a single simulation window [fromSecond, toSecond).
        public static Result Evaluate(CargoFit.Feature? declared, IReadOnlyList<Receipt> receipts,
            long fromSecond, long toSecond, long maxPieces, IReadOnlyDictionary<string, long> unitGrosze)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var conflicts = new List<(string, string)>();
            var totals = new List<(string, long)>();
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status, conflicts, totals, 0, 0);

            if (receipts == null) throw new ArgumentNullException(nameof(receipts));
            if (unitGrosze == null) throw new ArgumentNullException(nameof(unitGrosze));
            if (fromSecond < 0 || fromSecond >= toSecond) throw new ArgumentOutOfRangeException(nameof(fromSecond));
            if (maxPieces < 0) throw new ArgumentOutOfRangeException(nameof(maxPieces));

            var ordinal = StringComparer.Ordinal;
            var prices = new Dictionary<string, long>(ordinal);
            foreach (var price in unitGrosze)
            {
                if (string.IsNullOrWhiteSpace(price.Key) || price.Value < 0)
                    throw new ArgumentException("Invalid crate price.", nameof(unitGrosze));
                prices.Add(price.Key, price.Value);
            }

            var issuers = new SortedDictionary<string, SortedDictionary<string, Group>>(ordinal);
            foreach (var receipt in receipts)
            {
                if (receipt.Second < 0) throw new ArgumentOutOfRangeException(nameof(receipts));
                if (receipt.Second < fromSecond || receipt.Second >= toSecond) continue;
                if (string.IsNullOrWhiteSpace(receipt.Issuer) || string.IsNullOrWhiteSpace(receipt.Number) ||
                    receipt.Rows == null || receipt.Rows.Count == 0)
                    throw new ArgumentException("Incomplete receipt.", nameof(receipts));

                var counts = new SortedDictionary<string, long>(ordinal);
                foreach (var row in receipt.Rows)
                {
                    if (string.IsNullOrWhiteSpace(row.Type) || !prices.ContainsKey(row.Type) || row.Count <= 0)
                        throw new ArgumentException("Invalid crate row.", nameof(receipts));
                    counts.TryGetValue(row.Type, out long previous);
                    counts[row.Type] = checked(previous + row.Count);
                }

                if (!issuers.TryGetValue(receipt.Issuer, out var numbers))
                    issuers.Add(receipt.Issuer, numbers = new SortedDictionary<string, Group>(ordinal));
                if (!numbers.TryGetValue(receipt.Number, out var group))
                    numbers.Add(receipt.Number, new Group(counts));
                else if (!group.Counts.SequenceEqual(counts))
                    group.Conflict = true;
            }

            // Apply the limit and prices only after the last possible contradiction.
            var sums = new SortedDictionary<string, long>(ordinal);
            long pieces = 0, grosze = 0;
            int accepted = 0;
            foreach (var issuer in issuers)
            foreach (var number in issuer.Value)
            {
                if (number.Value.Conflict)
                {
                    conflicts.Add((issuer.Key, number.Key));
                    continue;
                }
                accepted++;
                foreach (var pair in number.Value.Counts)
                {
                    pieces = checked(pieces + pair.Value);
                    if (pieces > maxPieces) throw new ArgumentOutOfRangeException(nameof(maxPieces));
                    sums.TryGetValue(pair.Key, out long previous);
                    sums[pair.Key] = checked(previous + pair.Value);
                    grosze = checked(grosze + pair.Value * prices[pair.Key]);
                }
            }
            foreach (var pair in sums) totals.Add((pair.Key, pair.Value));
            return new Result(status, conflicts, totals, grosze, accepted);
        }

        private sealed class Group
        {
            internal readonly SortedDictionary<string, long> Counts;
            internal bool Conflict;

            internal Group(SortedDictionary<string, long> counts) => Counts = counts;
        }
    }
}
