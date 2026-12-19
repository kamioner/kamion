using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragColourSwap
    {
        public readonly struct Route
        {
            public readonly string Id;
            public readonly string[] Allowed;

            public Route(string id, params string[] allowed)
            {
                Id = id;
                Allowed = allowed;
            }
        }

        public enum Outcome { Blocked, InvalidData, Complete, Partial, Infeasible }

        public sealed class Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly int Served;
            // Null plan means no calculation. A null SetId means an unserved route.
            public readonly IReadOnlyList<(string RouteId, string SetId)> Plan;

            internal Result(CargoFit.Verdict fit, Outcome status,
                (string, string)[] plan = null, int served = 0)
            {
                Fit = fit;
                Status = status;
                Plan = plan == null ? null : Array.AsReadOnly(plan);
                Served = served;
            }
        }

        public static Result Solve(CargoFit.Feature? declared, string[] sets, Route[] routes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Blocked);

            var ordered = ValidateAndSort(sets, routes);
            if (ordered == null) return new Result(fit, Outcome.InvalidData);

            var taken = new HashSet<string>(StringComparer.Ordinal);
            int maximum = Match(ordered, 0, taken, ordered.Length);
            var plan = new (string, string)[ordered.Length];
            for (int i = 0; i < ordered.Length; i++)
            {
                string chosen = null;
                if (taken.Count < maximum)
                {
                    // Freeze the smallest feasible prefix. Only skip if all sets fail.
                    foreach (string set in ordered[i].Allowed)
                    {
                        if (!taken.Add(set)) continue;
                        int needed = maximum - taken.Count;
                        if (Match(ordered, i + 1, taken, needed) == needed)
                        {
                            chosen = set;
                            break;
                        }
                        taken.Remove(set);
                    }
                }
                plan[i] = (ordered[i].Id, chosen);
            }
            var status = maximum == ordered.Length ? Outcome.Complete :
                maximum == 0 ? Outcome.Infeasible : Outcome.Partial;
            return new Result(fit, status, plan, maximum);
        }

        private static Route[] ValidateAndSort(string[] sets, Route[] routes)
        {
            if (sets == null || routes == null) return null;
            var inventory = new HashSet<string>(StringComparer.Ordinal);
            foreach (string set in sets)
                if (string.IsNullOrWhiteSpace(set) || !inventory.Add(set)) return null;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new Route[routes.Length];
            for (int i = 0; i < routes.Length; i++)
            {
                var route = routes[i];
                if (string.IsNullOrWhiteSpace(route.Id) || !ids.Add(route.Id) ||
                    route.Allowed == null) return null;
                var options = (string[])route.Allowed.Clone();
                Array.Sort(options, StringComparer.Ordinal);
                for (int j = 0; j < options.Length; j++)
                    if (!inventory.Contains(options[j]) ||
                        (j > 0 && options[j] == options[j - 1])) return null;
                ordered[i] = new Route(route.Id, options);
            }
            Array.Sort(ordered, (a, b) => string.CompareOrdinal(a.Id, b.Id));
            return ordered;
        }

        // Find augmenting paths iteratively. Counts are bounded by routes.Length.
        private static int Match(Route[] routes, int start, HashSet<string> taken, int target)
        {
            if (target == 0) return 0;
            var owner = new Dictionary<string, int>(StringComparer.Ordinal);
            var assigned = new string[routes.Length];
            var parent = new Dictionary<string, int>(StringComparer.Ordinal);
            var queue = new Queue<int>();
            for (int root = start; root < routes.Length && owner.Count < target; root++)
            {
                parent.Clear();
                queue.Clear();
                queue.Enqueue(root);
                bool found = false;
                while (!found && queue.Count > 0)
                {
                    int route = queue.Dequeue();
                    foreach (string set in routes[route].Allowed)
                    {
                        if (taken.Contains(set) || parent.ContainsKey(set)) continue;
                        parent.Add(set, route);
                        if (owner.TryGetValue(set, out int occupied))
                        {
                            queue.Enqueue(occupied);
                            continue;
                        }
                        // Follow the free set back to the unmatched root.
                        string free = set;
                        while (free != null)
                        {
                            int next = parent[free];
                            owner[free] = next;
                            string previous = assigned[next];
                            assigned[next] = free;
                            free = previous;
                        }
                        found = true;
                        break;
                    }
                }
            }
            return owner.Count;
        }
    }
}
