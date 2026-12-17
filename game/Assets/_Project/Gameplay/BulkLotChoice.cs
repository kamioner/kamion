using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BulkLotChoice
    {
        public readonly struct Lot
        {
            public readonly string Id;
            public readonly long Kg;
            public readonly long Liters;

            public Lot(string id, long kg, long liters)
            {
                Id = id;
                Kg = kg;
                Liters = liters;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Status;
            public readonly IReadOnlyList<string> Ids;
            public readonly long Kg, Liters, NodesVisited;
            public readonly bool OptimalityProven;

            internal Result(CargoFit.Verdict status, string[] ids, long kg, long liters,
                long nodes, bool proven)
            {
                Status = status;
                Ids = Array.AsReadOnly(ids);
                Kg = kg;
                Liters = liters;
                NodesVisited = nodes;
                OptimalityProven = proven;
            }
        }

        // One node is the empty set or a feasible extension by one whole lot.
        public static Result Choose(CargoFit.Feature? declared, IReadOnlyList<Lot> lots,
            long maxKg, long maxLiters, long nodeBudget)
        {
            var status = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status, Array.Empty<string>(), 0, 0, 0, false);

            if (lots == null) throw new ArgumentNullException(nameof(lots));
            if (maxKg < 0) throw new ArgumentOutOfRangeException(nameof(maxKg));
            if (maxLiters < 0) throw new ArgumentOutOfRangeException(nameof(maxLiters));
            if (nodeBudget < 0) throw new ArgumentOutOfRangeException(nameof(nodeBudget));

            var sorted = new Lot[lots.Count];
            for (int i = 0; i < sorted.Length; i++)
            {
                var lot = lots[i];
                if (string.IsNullOrWhiteSpace(lot.Id) || lot.Kg <= 0 || lot.Liters <= 0)
                    throw new ArgumentException("Expected an ID and positive kg and liters.", nameof(lots));
                sorted[i] = lot;
            }
            Array.Sort(sorted, (a, b) => StringComparer.Ordinal.Compare(a.Id, b.Id));
            for (int i = 1; i < sorted.Length; i++)
                if (StringComparer.Ordinal.Equals(sorted[i - 1].Id, sorted[i].Id))
                    throw new ArgumentException("Duplicate lot ID.", nameof(lots));

            // Iterative preorder visits ID lists in ordinal lexicographic order.
            // Thus the first occurrence of each mass wins all subsequent ties.
            var path = new Stack<int>();
            var ids = new List<string>();
            string[] best = Array.Empty<string>();
            long kg = 0, liters = 0, bestKg = 0, bestLiters = 0;
            if (nodeBudget == 0) return new Result(status, best, 0, 0, 0, false);
            long nodes = 1;
            int next = 0;
            while (bestKg < maxKg)
            {
                if (next == sorted.Length)
                {
                    if (path.Count == 0) break;
                    int previous = path.Pop();
                    ids.RemoveAt(ids.Count - 1);
                    kg -= sorted[previous].Kg;
                    liters -= sorted[previous].Liters;
                    next = previous + 1;
                    continue;
                }

                int index = next++;
                var lot = sorted[index];
                if (lot.Kg > maxKg - kg || lot.Liters > maxLiters - liters) continue;
                if (nodes == nodeBudget)
                    return new Result(status, best, bestKg, bestLiters, nodes, false);

                nodes++;
                path.Push(index);
                ids.Add(lot.Id);
                kg += lot.Kg;
                liters += lot.Liters;
                if (kg > bestKg)
                {
                    bestKg = kg;
                    bestLiters = liters;
                    best = ids.ToArray();
                }
            }
            return new Result(status, best, bestKg, bestLiters, nodes, true);
        }
    }
}
