using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapAccess
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string RecipientId;

            public Pallet(string id, string recipientId)
            {
                Id = id;
                RecipientId = recipientId;
            }
        }

        public enum Outcome { Skipped, InvalidData, Infeasible, Completed }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly int PeakBuffer;
            public readonly long BlockingMoves;

            internal Result(CargoFit.Verdict fit, Outcome status, int peak = 0, long moves = 0)
            {
                Fit = fit;
                Status = status;
                PeakBuffer = peak;
                BlockingMoves = moves;
            }
        }

        // Stops may cover a route prefix. Each requested recipient needs a load.
        // Failed plans expose no partial movements.
        public static Result Evaluate(CargoFit.Feature? declared, Pallet[][] stacks,
            string[] stops, int bufferCapacity = int.MaxValue)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);

            var invalid = new Result(fit, Outcome.InvalidData);
            var infeasible = new Result(fit, Outcome.Infeasible);
            if (stacks == null || stops == null || bufferCapacity < 0)
                return invalid;

            var requested = new HashSet<string>(StringComparer.Ordinal);
            foreach (string stop in stops)
                if (string.IsNullOrWhiteSpace(stop) || !requested.Add(stop))
                    return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var remaining = new List<Pallet>[stacks.Length];
            for (int i = 0; i < stacks.Length; i++)
            {
                if (stacks[i] == null) return invalid;
                foreach (var pallet in stacks[i])
                {
                    if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                        string.IsNullOrWhiteSpace(pallet.RecipientId))
                        return invalid;
                    requested.Remove(pallet.RecipientId);
                }
                remaining[i] = new List<Pallet>(stacks[i]);
            }
            if (requested.Count != 0) return infeasible;

            int peak = 0;
            long moves = 0;
            foreach (string stop in stops)
            {
                foreach (var stack in remaining)
                {
                    int deepest = stack.FindLastIndex(p => p.RecipientId == stop);
                    if (deepest < 0) continue;

                    // Stable compaction of the prefix models returning the buffer
                    // in reverse removal order. The suffix stays below it.
                    int buffered = 0;
                    for (int i = 0; i <= deepest; i++)
                        if (stack[i].RecipientId != stop)
                            stack[buffered++] = stack[i];

                    if (buffered > bufferCapacity) return infeasible;
                    peak = Math.Max(peak, buffered);
                    long roundTrip = 2L * buffered;
                    if (moves > long.MaxValue - roundTrip) return invalid;
                    moves += roundTrip;
                    stack.RemoveRange(buffered, deepest + 1 - buffered);
                }
            }
            return new Result(fit, Outcome.Completed, peak, moves);
        }
    }
}
