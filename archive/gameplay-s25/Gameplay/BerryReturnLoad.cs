using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryReturnLoad
    {
        public readonly struct Stack
        {
            public readonly string Id;
            public readonly int Pallets;

            public Stack(string id, int pallets)
            {
                Id = id;
                Pallets = pallets;
            }
        }

        public enum Outcome { InvalidData, Infeasible, Success }

        public sealed class Plan
        {
            public IReadOnlyList<string> StackIds { get; }
            public long Pallets { get; }
            public long MassGrams { get; }

            internal Plan(string[] ids, long pallets, long massGrams)
            {
                StackIds = Array.AsReadOnly(ids);
                Pallets = pallets;
                MassGrams = massGrams;
            }
        }

        private sealed class Path
        {
            public readonly string Id;
            public readonly Path Next;

            public Path(string id, Path next)
            {
                Id = id;
                Next = next;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, Plan Load) Select(
            CargoFit.Feature? declared, IReadOnlyList<Stack> stacks,
            long palletGrams, long maxGrams, int maxStacks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (stacks == null || palletGrams <= 0 || maxGrams < 0 || maxStacks < 0)
                return (fit, Outcome.InvalidData, null);

            long capacity = maxGrams / palletGrams;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var candidates = new List<Stack>();
            foreach (var stack in stacks)
            {
                if (string.IsNullOrWhiteSpace(stack.Id) || stack.Id != stack.Id.Trim() ||
                    !ids.Add(stack.Id) || stack.Pallets <= 0 || stack.Pallets > long.MaxValue / palletGrams)
                    return (fit, Outcome.InvalidData, null);
                if (stack.Pallets <= capacity) candidates.Add(stack);
            }

            int limit = Math.Min(maxStacks, candidates.Count);
            if (limit == 0) return (fit, Outcome.Infeasible, null);

            // For equal count and sum, taking the new smallest ID always wins.
            // Descending counts prevent taking the same stack twice.
            candidates.Sort((a, b) => string.CompareOrdinal(b.Id, a.Id));
            var paths = new List<Dictionary<long, Path>> { new Dictionary<long, Path> { [0] = null } };
            long best = 0;
            foreach (var stack in candidates)
            {
                if (paths.Count <= limit) paths.Add(new Dictionary<long, Path>());
                for (int count = paths.Count - 1; count > 0; count--)
                {
                    foreach (var previous in paths[count - 1])
                    {
                        if (previous.Key > capacity - stack.Pallets) continue;
                        long sum = previous.Key + stack.Pallets;
                        paths[count][sum] = new Path(stack.Id, previous.Value);
                        best = Math.Max(best, sum);
                    }
                }
            }

            // Equal sums can use different numbers of stacks.
            Path winner = null;
            foreach (var layer in paths)
                if (layer.TryGetValue(best, out var path) && (winner == null || Earlier(path, winner)))
                    winner = path;

            var selected = new List<string>();
            for (; winner != null; winner = winner.Next) selected.Add(winner.Id);
            return (fit, Outcome.Success, new Plan(selected.ToArray(), best, checked(best * palletGrams)));
        }

        private static bool Earlier(Path a, Path b)
        {
            while (a != null && b != null)
            {
                int order = string.CompareOrdinal(a.Id, b.Id);
                if (order != 0) return order < 0;
                a = a.Next;
                b = b.Next;
            }
            return a == null && b != null;
        }
    }
}
