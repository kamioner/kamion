using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FencingSequence
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Success }

        public readonly struct Result
        {
            public readonly Status Status;
            public readonly int? Peak;
            public readonly string FirstOverLimitId;

            internal Result(Status status, int? peak = null, string firstOverLimitId = null)
            {
                Status = status;
                Peak = peak;
                FirstOverLimitId = firstOverLimitId;
            }
        }

        // Peak covers the entire permutation, even if the yard is too small.
        public static Result Evaluate(IReadOnlyList<string> fromDoors,
            IReadOnlyList<string> required, int yardLimit, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);

            var invalid = new Result(Status.InvalidData);
            if (yardLimit < 0 || fromDoors == null || required == null ||
                fromDoors.Count < 0 || fromDoors.Count != required.Count)
                return invalid;

            var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < fromDoors.Count; i++)
            {
                string id = fromDoors[i];
                if (string.IsNullOrWhiteSpace(id) || !remaining.TryAdd(id, i))
                    return invalid;
            }

            int next = 0, peak = 0;
            string first = null;
            for (int i = 0; i < required.Count; i++)
            {
                string id = required[i];
                if (id == null || !remaining.TryGetValue(id, out int position))
                    return invalid;
                remaining.Remove(id);

                // Earlier positions are directly accessible in the yard.
                if (position < next) continue;

                // Of the pallets before this one, exactly i have been delivered.
                int occupied = position - i;
                if (occupied > peak) peak = occupied;
                if (first == null && occupied > yardLimit)
                    first = fromDoors[i + yardLimit]; // strictly below position
                next = position + 1;
            }

            return new Result(first == null ? Status.Success : Status.NoSolution, peak, first);
        }
    }
}
