using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailExpoRamp
    {
        public readonly struct Result
        {
            public readonly int Peak;
            // One-based assembly step, null when capacity suffices.
            public readonly int? FirstOverflowStep;

            internal Result(int peak, int? firstOverflowStep)
            {
                Peak = peak;
                FirstOverflowStep = firstOverflowStep;
            }
        }

        // Each stack starts at the top. Order must list every crate exactly once.
        // Invalid manifests throw, insufficient space still returns the required peak.
        public static (CargoFit.Verdict Status, Result? Operation) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<IReadOnlyList<string>> stacks,
            IReadOnlyList<string> order, int capacity)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (stacks == null) throw new ArgumentNullException(nameof(stacks));
            if (order == null) throw new ArgumentNullException(nameof(order));

            var positions = new Dictionary<string, (int Stack, int Depth)>(StringComparer.Ordinal);
            for (int s = 0; s < stacks.Count; s++)
            {
                var stack = stacks[s] ?? throw new ArgumentException("Missing stack.", nameof(stacks));
                if (stack.Count > order.Count - positions.Count)
                    throw new ArgumentException("Too few assembly steps.", nameof(order));
                for (int d = 0; d < stack.Count; d++)
                {
                    string id = stack[d];
                    if (string.IsNullOrWhiteSpace(id) || !positions.TryAdd(id, (s, d)))
                        throw new ArgumentException("Invalid or duplicate crate ID.", nameof(stacks));
                }
            }
            if (positions.Count != order.Count)
                throw new ArgumentException("Expected one step per crate.", nameof(order));

            var top = new int[stacks.Count];
            int buffered = 0, peak = 0;
            int? first = null;
            for (int i = 0; i < order.Count; i++)
            {
                string id = order[i];
                if (id == null || !positions.Remove(id, out var target))
                    throw new ArgumentException("Unknown or repeated crate.", nameof(order));

                int blockers = target.Depth - top[target.Stack];
                if (blockers < 0)
                {
                    // Already lifted, and still unassembled because Remove succeeded.
                    buffered--;
                    continue;
                }

                // Every blocker must stay until its own step. Lifting only these
                // crates attains the lower bound at every step.
                buffered = checked(buffered + blockers);
                top[target.Stack] = target.Depth + 1;
                peak = Math.Max(peak, buffered);
                if (buffered > capacity && !first.HasValue) first = i + 1;
            }
            return (status, new Result(peak, first));
        }
    }
}
