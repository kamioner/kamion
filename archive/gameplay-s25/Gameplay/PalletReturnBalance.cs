using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class PalletReturnBalance
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Overflow, Shortage, Complete }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyDictionary<string, int> FinalCounts { get; }
            public int MoveIndex { get; }
            public long Missing { get; }

            internal Result(Status state, int moveIndex = -1, long missing = 0,
                Dictionary<string, int> counts = null)
            {
                State = state;
                MoveIndex = moveIndex;
                Missing = missing;
                FinalCounts = counts == null ? null : new ReadOnlyDictionary<string, int>(counts);
            }
        }

        // Stops are nonnegative route ordinals. Within a stop, input order decides.
        // Positive deltas receive empty carriers, negative deltas issue them.
        // MoveIndex is zero-based (-1 outside a move). Only Complete has FinalCounts.
        public static Result Calculate(CargoFit.Feature? declared,
            IReadOnlyDictionary<string, int> initial,
            IReadOnlyList<(int Stop, string Format, int Delta)> moves)
        {
            var gate = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (gate.Status == CargoFit.Verdict.Incompatible)
                return new Result(Status.Incompatible);
            if (gate.Status != CargoFit.Verdict.Compatible)
                return new Result(Status.Unknown);
            if (initial == null || moves == null)
                return new Result(Status.InvalidInput);

            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var item in initial)
            {
                if (!ValidFormat(item.Key) || item.Value < 0 || !counts.TryAdd(item.Key, item.Value))
                    return new Result(Status.InvalidInput);
            }

            int previousStop = 0;
            for (int i = 0; i < moves.Count; i++)
            {
                var (stop, format, delta) = moves[i];
                if (stop < previousStop || !ValidFormat(format) || delta == 0)
                    return new Result(Status.InvalidInput, i);

                counts.TryGetValue(format, out int available);
                long next = (long)available + delta;
                if (next < 0)
                    return new Result(Status.Shortage, i, -next);
                if (next > int.MaxValue)
                    return new Result(Status.Overflow, i);

                counts[format] = (int)next;
                previousStop = stop;
            }
            return new Result(Status.Complete, counts: counts);
        }

        private static bool ValidFormat(string format) =>
            !string.IsNullOrWhiteSpace(format) && format.Trim() == format;
    }
}
