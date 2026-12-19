using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KilnTileCorners
    {
        // One definition per pattern. Zero ordered pairs represents unordered stock.
        public readonly struct Pattern
        {
            public readonly string Id;
            public readonly long OrderedPairs, Left, Right;

            public Pattern(string id, long orderedPairs, long left, long right)
            {
                Id = id;
                OrderedPairs = orderedPairs;
                Left = left;
                Right = right;
            }
        }

        public readonly struct Balance
        {
            public readonly string Id;
            public readonly long CompletePairs, UsedPairs;
            public readonly long MissingLeft, MissingRight, UnusedLeft, UnusedRight;

            internal Balance(Pattern pattern)
            {
                Id = pattern.Id;
                CompletePairs = Math.Min(pattern.Left, pattern.Right);
                UsedPairs = Math.Min(pattern.OrderedPairs, CompletePairs);
                MissingLeft = Math.Max(0, pattern.OrderedPairs - pattern.Left);
                MissingRight = Math.Max(0, pattern.OrderedPairs - pattern.Right);
                // Only complete pairs leave stock, even when one side is scarce.
                UnusedLeft = pattern.Left - UsedPairs;
                UnusedRight = pattern.Right - UsedPairs;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Balance> Patterns { get; }
            public long UsedPairs { get; }
            public bool Fulfilled { get; }

            internal Result(Balance[] patterns, long usedPairs, bool fulfilled)
            {
                Patterns = Array.AsReadOnly(patterns);
                UsedPairs = usedPairs;
                Fulfilled = fulfilled;
            }
        }

        // Keep caller order. Invalid definitions throw, shortages return a partial result.
        public static (CargoFit.Verdict Status, Result Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<Pattern> patterns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (patterns == null) throw new ArgumentNullException(nameof(patterns));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var balances = new Balance[patterns.Count];
            long used = 0;
            bool fulfilled = true;
            for (int i = 0; i < balances.Length; i++)
            {
                Pattern pattern = patterns[i];
                if (string.IsNullOrWhiteSpace(pattern.Id) || pattern.Id != pattern.Id.Trim() ||
                    !ids.Add(pattern.Id))
                    throw new ArgumentException($"Invalid or duplicate pattern ID at index {i}.", nameof(patterns));
                if (pattern.OrderedPairs < 0 || pattern.Left < 0 || pattern.Right < 0)
                    throw new ArgumentOutOfRangeException(nameof(patterns), $"Negative count at index {i}.");

                var balance = new Balance(pattern);
                balances[i] = balance;
                used = checked(used + balance.UsedPairs);
                if (balance.UsedPairs < pattern.OrderedPairs) fulfilled = false;
            }
            return (fit.Status, new Result(balances, used, fulfilled));
        }
    }
}
