using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LetterpressCasePick
    {
        public readonly struct Amount
        {
            public readonly string Symbol;
            public readonly int Count;

            public Amount(string symbol, int count)
            {
                Symbol = symbol;
                Count = count;
            }
        }

        public sealed class Case
        {
            public readonly string Id;
            public readonly int MassG;
            public readonly IReadOnlyList<Amount> Stock;

            public Case(string id, int massG, params Amount[] stock)
            {
                Id = id;
                MassG = massG;
                Stock = stock;
            }
        }

        public enum Outcome { Blocked, InvalidData, Infeasible, Planned }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly long? MassG;
            public readonly IReadOnlyList<string> CaseIds;

            internal Result(CargoFit.Verdict fit, Outcome status, long? mass = null, string[] ids = null)
            {
                Fit = fit;
                Status = status;
                MassG = mass;
                CaseIds = ids == null ? null : Array.AsReadOnly(ids);
            }
        }

        // Each list defines a symbol at most once. Extra stock is allowed.
        private static bool Valid(IReadOnlyList<Amount> amounts)
        {
            if (amounts == null) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in amounts)
                if (string.IsNullOrWhiteSpace(item.Symbol) || item.Count <= 0 || !seen.Add(item.Symbol))
                    return false;
            return true;
        }

        public static Result Pick(CargoFit.Feature? declared, IReadOnlyList<Amount> demand,
            IReadOnlyList<Case> cases)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return new Result(fit, Outcome.Blocked);
            var invalid = new Result(fit, Outcome.InvalidData);
            if (cases == null || !Valid(demand)) return invalid;

            // At most Int32.MaxValue cases, each contributing at most Int32.MaxValue
            // grams and units per symbol. Both sums fit in Int64.
            var remaining = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in demand) remaining.Add(item.Symbol, item.Count);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var sorted = new List<Case>();
            foreach (var c in cases)
            {
                if (c == null || string.IsNullOrWhiteSpace(c.Id) || !seen.Add(c.Id) ||
                    c.MassG <= 0 || !Valid(c.Stock)) return invalid;
                foreach (var item in c.Stock)
                    if (remaining.ContainsKey(item.Symbol))
                    {
                        sorted.Add(c);
                        break;
                    }
            }
            sorted.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

            // Iterative DFS visits subsets in ordinal list order. Keep the first
            // equal mass/count plan. Positive masses exclude all its supersets.
            // Worst case O(2^n * (n + s)) time, O(n + d) search space for n
            // relevant cases, s max stock entries per case and d demanded symbols.
            var path = new Stack<int>();
            long mass = 0, best = long.MaxValue;
            string[] ids = null;
            int next = 0, missing = remaining.Count;
            while (true)
            {
                if (missing == 0)
                {
                    if (mass < best || (mass == best && path.Count < ids.Length))
                    {
                        best = mass;
                        ids = new string[path.Count];
                        int end = ids.Length;
                        foreach (int i in path) ids[--end] = sorted[i].Id;
                    }
                }
                else if (next < sorted.Count && mass < best)
                {
                    var candidate = sorted[next++];
                    if (mass + candidate.MassG > best) continue;
                    bool useful = false;
                    foreach (var item in candidate.Stock)
                        if (remaining.TryGetValue(item.Symbol, out long need) && need > 0)
                        {
                            useful = true;
                            break;
                        }
                    if (!useful) continue;
                    path.Push(next - 1);
                    Apply(candidate, 1);
                    continue;
                }

                if (path.Count == 0) break;
                int last = path.Pop();
                Apply(sorted[last], -1);
                next = last + 1;
            }
            return ids == null ? new Result(fit, Outcome.Infeasible)
                : new Result(fit, Outcome.Planned, best, ids);

            void Apply(Case c, int direction)
            {
                mass += direction * c.MassG;
                foreach (var item in c.Stock)
                {
                    if (!remaining.TryGetValue(item.Symbol, out long before)) continue;
                    long after = before - direction * item.Count;
                    remaining[item.Symbol] = after;
                    if ((before > 0) != (after > 0)) missing -= direction;
                }
            }
        }
    }
}
