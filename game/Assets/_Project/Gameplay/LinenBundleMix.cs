using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LinenBundleMix
    {
        public readonly struct Bundle
        {
            public readonly string Id;
            public readonly int Pieces;
            public readonly int Stock;

            public Bundle(string id, int pieces, int stock)
            {
                Id = id;
                Pieces = pieces;
                Stock = stock;
            }
        }

        public enum Outcome { Blocked, Invalid, Impossible, Exact }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public int Count { get; }
            // Run-length encoding of the ordinal list, one ID per selected bundle.
            public IReadOnlyList<(string Id, int Quantity)> Picks { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, int count = 0,
                (string Id, int Quantity)[] picks = null)
            {
                Fit = fit;
                Status = status;
                Count = count;
                Picks = Array.AsReadOnly(picks ?? Array.Empty<(string, int)>());
            }
        }

        public static Result Solve(CargoFit.Feature? declared, int pieces, IReadOnlyList<Bundle> stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Blocked);
            if (pieces < 0 || stock == null)
                return new Result(fit, Outcome.Invalid);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var types = new List<Bundle>();
            foreach (var b in stock)
            {
                if (string.IsNullOrWhiteSpace(b.Id) || !ids.Add(b.Id) || b.Pieces <= 0 || b.Stock < 0)
                    return new Result(fit, Outcome.Invalid);
                if (b.Stock > 0 && b.Pieces <= pieces) types.Add(b);
            }
            if (pieces == 0) return new Result(fit, Outcome.Exact);
            types.Sort((x, y) => string.CompareOrdinal(x.Id, y.Id));

            foreach (var b in types)
                if (b.Pieces == pieces)
                    return new Result(fit, Outcome.Exact, 1, new[] { (b.Id, 1) });

            int n = types.Count;
            var capacity = new int[n + 1];
            var largest = new int[n + 1];
            for (int i = n - 1; i >= 0; --i)
            {
                var b = types[i];
                capacity[i] = (int)Math.Min(pieces, capacity[i + 1] + (long)b.Pieces * b.Stock);
                largest[i] = Math.Max(largest[i + 1], b.Pieces);
            }

            // Iterative depth-first search. More copies of the earliest ID come first,
            // so an equal-length solution can never improve the incumbent.
            var quantity = new int[n];
            var remaining = new int[n + 1];
            var used = new int[n + 1];
            remaining[0] = pieces;
            long best = long.MaxValue;
            int[] winner = null;
            // At the same depth and remainder all future choices are identical.
            var prefixes = new Dictionary<(int Depth, int Left), int>();
            int depth = 0;
            bool entering = true;
            while (depth >= 0)
            {
                int left = remaining[depth];
                if (left == 0 && used[depth] < best)
                {
                    best = used[depth];
                    winner = new int[depth];
                    Array.Copy(quantity, winner, depth);
                }
                if (entering && left > 0 && left <= capacity[depth])
                {
                    if (prefixes.TryGetValue((depth, left), out int previous) && previous <= used[depth])
                    {
                        --depth;
                        entering = false;
                        continue;
                    }
                    prefixes[(depth, left)] = used[depth];
                }
                if (left > 0 && left <= capacity[depth])
                {
                    var b = types[depth];
                    if (entering) quantity[depth] = Math.Min(b.Stock, left / b.Pieces);
                    else --quantity[depth];
                    int take = quantity[depth];
                    if (take >= 0)
                    {
                        // Products and counts are bounded by the positive order size.
                        int rest = left - take * b.Pieces;
                        int count = used[depth] + take;
                        int max = Math.Max(1, largest[depth + 1]);
                        // If the current type is largest, taking fewer cannot lower
                        // this bound. Otherwise use the bound for the entire suffix.
                        long bound = max > b.Pieces
                            ? used[depth] + (left + (long)max - 1) / max
                            : count + (rest + (long)max - 1) / max;
                        if (rest <= capacity[depth + 1] && bound < best)
                        {
                            remaining[depth + 1] = rest;
                            used[depth + 1] = count;
                            ++depth;
                            entering = true;
                            continue;
                        }
                    }
                }
                --depth;
                entering = false;
            }

            if (winner == null) return new Result(fit, Outcome.Impossible);
            var picks = new List<(string, int)>();
            for (int i = 0; i < winner.Length; ++i)
                if (winner[i] > 0) picks.Add((types[i].Id, winner[i]));
            return new Result(fit, Outcome.Exact, (int)best, picks.ToArray());
        }
    }
}
