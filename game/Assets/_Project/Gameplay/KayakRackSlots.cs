using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // One simultaneous load. Holes are numbered 1..holeCount, pairs are unordered.
    public static class KayakRackSlots
    {
        public enum Outcome { NotChecked, InvalidData, Impossible, Planned }

        public readonly struct Boat
        {
            public readonly string Id;
            public readonly IReadOnlyList<(int First, int Second)> Allowed;

            public Boat(string id, params (int First, int Second)[] allowed)
            {
                Id = id;
                Allowed = allowed;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly IReadOnlyList<(string Id, int First, int Second)> Plan;

            internal Result(CargoFit.Verdict fit, Outcome status,
                (string, int, int)[] plan = null)
            {
                Fit = fit;
                Status = status;
                Plan = Array.AsReadOnly(plan ?? Array.Empty<(string, int, int)>());
            }
        }

        public static Result Solve(CargoFit.Feature? declared, int holeCount, IReadOnlyList<Boat> boats)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotChecked);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (holeCount < 0 || boats == null) return invalid;

            var ordered = new List<Boat>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var impossible = boats.Count > holeCount / 2;
            foreach (var boat in boats)
            {
                if (string.IsNullOrWhiteSpace(boat.Id) || !ids.Add(boat.Id) || boat.Allowed == null)
                    return invalid;

                var pairs = new SortedSet<(int, int)>();
                foreach (var (a, b) in boat.Allowed)
                {
                    var lo = Math.Min(a, b);
                    var hi = Math.Max(a, b);
                    if (lo < 1 || hi > holeCount || lo == hi || !pairs.Add((lo, hi)))
                        return invalid;
                }

                impossible |= pairs.Count == 0;
                var options = new (int, int)[pairs.Count];
                pairs.CopyTo(options);
                ordered.Add(new Boat(boat.Id, options));
            }

            var failure = new Result(fit, Outcome.Impossible);
            if (impossible) return failure;
            ordered.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

            // Iterative DFS. Each cursor points past the last pair tried at its depth.
            var used = new HashSet<int>();
            var next = new int[ordered.Count];
            var plan = new (string Id, int First, int Second)[ordered.Count];
            int depth = 0;
            while (depth < ordered.Count)
            {
                var boat = ordered[depth];
                if (next[depth] == boat.Allowed.Count)
                {
                    if (depth == 0) return failure;
                    next[depth] = 0;
                    depth--;
                    used.Remove(plan[depth].First);
                    used.Remove(plan[depth].Second);
                    continue;
                }

                var (first, second) = boat.Allowed[next[depth]++];
                if (used.Contains(first) || used.Contains(second)) continue;
                used.Add(first);
                used.Add(second);
                plan[depth++] = (boat.Id, first, second);
            }
            return new Result(fit, Outcome.Planned, plan);
        }
    }
}
