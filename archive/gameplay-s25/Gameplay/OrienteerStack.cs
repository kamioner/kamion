using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrienteerStack
    {
        public readonly struct Stack
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> TopFirst;

            public Stack(string id, IReadOnlyList<string> topFirst)
            {
                Id = id;
                TopFirst = topFirst;
            }
        }

        public enum Outcome { InvalidData, Completed, Blocked }

        public sealed class Result
        {
            public Outcome Status { get; }
            public int IssuedCount { get; }
            public string StackId { get; }
            public string TargetId { get; }
            public IReadOnlyList<string> Blockers { get; }

            internal Result(Outcome status, int issued = 0, string stackId = null,
                string targetId = null, string[] blockers = null)
            {
                Status = status;
                IssuedCount = issued;
                StackId = stackId;
                TargetId = targetId;
                Blockers = Array.AsReadOnly(blockers ?? Array.Empty<string>());
            }
        }

        // Each crate is defined once and may be requested at most once.
        public static (CargoFit.Verdict Fit, Result Operation) Check(
            CargoFit.Feature? declared, IReadOnlyList<Stack> stacks, IReadOnlyList<string> order)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            var invalid = new Result(Outcome.InvalidData);
            if (stacks == null || order == null || stacks.Count < 0 || order.Count < 0)
                return (fit.Status, invalid);

            var tops = new Dictionary<string, int>(StringComparer.Ordinal);
            var locations = new Dictionary<string, (Stack Stack, int Depth)>(StringComparer.Ordinal);
            for (int i = 0; i < stacks.Count; i++)
            {
                var stack = stacks[i];
                if (string.IsNullOrWhiteSpace(stack.Id) || stack.TopFirst == null ||
                    stack.TopFirst.Count < 0 || !tops.TryAdd(stack.Id, 0))
                    return (fit.Status, invalid);

                for (int depth = 0; depth < stack.TopFirst.Count; depth++)
                {
                    string id = stack.TopFirst[depth];
                    if (string.IsNullOrWhiteSpace(id) || !locations.TryAdd(id, (stack, depth)))
                        return (fit.Status, invalid);
                }
            }

            // Validate even the suffix after a potential blockage.
            var requested = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < order.Count; i++)
            {
                string id = order[i];
                if (string.IsNullOrWhiteSpace(id) || !locations.ContainsKey(id) || !requested.Add(id))
                    return (fit.Status, invalid);
            }

            for (int i = 0; i < order.Count; i++)
            {
                string target = order[i];
                var (stack, depth) = locations[target];
                int top = tops[stack.Id];
                if (depth > top)
                {
                    var blockers = new string[depth - top];
                    for (int j = top; j < depth; j++)
                        blockers[j - top] = stack.TopFirst[j];
                    return (fit.Status, new Result(Outcome.Blocked, i, stack.Id, target, blockers));
                }

                // Unique requests guarantee depth == top < TopFirst.Count.
                tops[stack.Id] = checked(top + 1);
            }
            return (fit.Status, new Result(Outcome.Completed, order.Count));
        }
    }
}
