using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class OrchardRootWrap
    {
        public readonly struct Root
        {
            public readonly string Id;
            public readonly int DiameterMm;

            public Root(string id, int diameterMm)
            {
                Id = id;
                DiameterMm = diameterMm;
            }
        }

        public readonly struct Sleeve
        {
            public readonly string Id;
            public readonly int DiameterMm;
            public readonly int Count;

            public Sleeve(string id, int diameterMm, int count)
            {
                Id = id;
                DiameterMm = diameterMm;
                Count = count;
            }
        }

        public sealed class Result
        {
            // One entry per root in processing order. Null sleeve means shortage.
            public IReadOnlyList<(string RootId, string SleeveId)> Assignments { get; }
            public IReadOnlyList<Sleeve> Remaining { get; }
            public int ShortageCount { get; }

            internal Result((string, string)[] assignments, Sleeve[] remaining, int shortages)
            {
                Assignments = Array.AsReadOnly(assignments);
                Remaining = Array.AsReadOnly(remaining);
                ShortageCount = shortages;
            }
        }

        public static (CargoFit.Verdict Status, Result Outcome) Assign(
            CargoFit.Feature? declared, IReadOnlyList<Root> roots, IReadOnlyList<Sleeve> stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (roots == null) throw new ArgumentNullException(nameof(roots));
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var root in roots)
                if (string.IsNullOrWhiteSpace(root.Id) || !ids.Add(root.Id) || root.DiameterMm <= 0)
                    throw new ArgumentException("Expected unique root IDs and positive diameters.", nameof(roots));

            ids.Clear();
            foreach (var sleeve in stock)
                if (string.IsNullOrWhiteSpace(sleeve.Id) || !ids.Add(sleeve.Id) ||
                    sleeve.DiameterMm <= 0 || sleeve.Count < 0)
                    throw new ArgumentException("Invalid sleeve ID, diameter or quantity.", nameof(stock));

            var remaining = stock.OrderBy(s => s.DiameterMm).ThenBy(s => s.Id, StringComparer.Ordinal).ToArray();
            var assignments = new (string RootId, string SleeveId)[roots.Count];
            var available = new Stack<int>();
            int next = remaining.Length, index = 0, shortages = 0;
            foreach (var root in roots.OrderByDescending(r => r.DiameterMm).ThenBy(r => r.Id, StringComparer.Ordinal))
            {
                // Smaller roots retain all previous options. Push newly fitting sizes
                // in reverse order so the smallest available sleeve is always on top.
                while (next > 0 && remaining[next - 1].DiameterMm >= root.DiameterMm)
                {
                    next--;
                    if (remaining[next].Count > 0) available.Push(next);
                }

                if (available.Count == 0)
                {
                    assignments[index++] = (root.Id, null);
                    shortages++;
                    continue;
                }

                int i = available.Peek();
                var chosen = remaining[i];
                assignments[index++] = (root.Id, chosen.Id);
                remaining[i] = new Sleeve(chosen.Id, chosen.DiameterMm, chosen.Count - 1);
                if (chosen.Count == 1) available.Pop();
            }
            return (fit.Status, new Result(assignments, remaining, shortages));
        }
    }
}
