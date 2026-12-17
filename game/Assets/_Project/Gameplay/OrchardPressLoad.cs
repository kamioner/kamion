using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardPressLoad
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly int FruitKg;
            public readonly int GrossKg;

            public Pallet(string id, int fruitKg, int grossKg)
            {
                Id = id;
                FruitKg = fruitKg;
                GrossKg = grossKg;
            }
        }

        public sealed class Result
        {
            public Status Outcome { get; }
            public int FruitKg { get; }
            public int GrossKg { get; }
            public IReadOnlyList<string> Ids { get; }

            internal Result(Status outcome, int fruitKg = 0, int grossKg = 0, string[] ids = null)
            {
                Outcome = outcome;
                FruitKg = fruitKg;
                GrossKg = grossKg;
                Ids = Array.AsReadOnly(ids ?? Array.Empty<string>());
            }
        }

        // Immutable suffix shared by plans that use the same remaining pallets.
        private sealed class Plan
        {
            public readonly string Id;
            public readonly int FruitKg;
            public readonly Plan Tail;

            public Plan(Pallet pallet, Plan tail)
            {
                Id = pallet.Id;
                FruitKg = checked(pallet.FruitKg + (tail?.FruitKg ?? 0));
                Tail = tail;
            }
        }

        public static Result Select(CargoFit.Feature? declared, IReadOnlyList<Pallet> pallets,
            int slots, int maxGrossKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown);

            if (pallets == null || slots < 0 || maxGrossKg < 0)
                return new Result(Status.InvalidInput);

            var sorted = new List<Pallet>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in pallets)
            {
                if (string.IsNullOrWhiteSpace(p.Id) || !ids.Add(p.Id) ||
                    p.FruitKg <= 0 || p.GrossKg < p.FruitKg)
                    return new Result(Status.InvalidInput);
                if (p.GrossKg <= maxGrossKg) sorted.Add(p);
            }
            if (slots == 0 || sorted.Count == 0) return new Result(Status.NoSolution);

            sorted.Sort((a, b) => string.CompareOrdinal(b.Id, a.Id));
            // Exact count and gross kg. Descending counts prevent reusing a pallet.
            var rows = new List<Dictionary<int, Plan>> { new Dictionary<int, Plan> { [0] = null } };
            Plan best = null;
            int bestGross = 0;
            foreach (var p in sorted)
            {
                if (rows.Count <= slots) rows.Add(new Dictionary<int, Plan>());
                for (int count = rows.Count - 1; count > 0; --count)
                {
                    var row = rows[count];
                    foreach (var previous in rows[count - 1])
                    {
                        // Fruit <= gross, so this bound protects both additions.
                        if (previous.Key > maxGrossKg - p.GrossKg) continue;
                        int gross = previous.Key + p.GrossKg;
                        int fruit = (previous.Value?.FruitKg ?? 0) + p.FruitKg;
                        if (row.TryGetValue(gross, out var old) && old.FruitKg > fruit) continue;

                        // On equality the new plan starts with a smaller ID than any
                        // older plan. Within this iteration equal heads can occur
                        // across counts, so compare those suffixes explicitly.
                        var plan = new Plan(p, previous.Value);
                        row[gross] = plan;
                        if (best == null || fruit > best.FruitKg ||
                            (fruit == best.FruitKg && (gross < bestGross ||
                            (gross == bestGross && ComesFirst(plan, best)))))
                        {
                            best = plan;
                            bestGross = gross;
                        }
                    }
                }
            }

            var chosen = new List<string>();
            for (var node = best; node != null; node = node.Tail) chosen.Add(node.Id);
            return new Result(Status.Success, best.FruitKg, bestGross, chosen.ToArray());
        }

        private static bool ComesFirst(Plan a, Plan b)
        {
            while (a != null && b != null)
            {
                int order = string.CompareOrdinal(a.Id, b.Id);
                if (order != 0) return order < 0;
                a = a.Tail;
                b = b.Tail;
            }
            return b != null;
        }
    }
}
