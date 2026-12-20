using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class WindowRackExchange
    {
        public enum Action { Deliver, Unload, Collect }
        public enum Outcome { NoPlan, InvalidData, RackAbsent, WindowAbsent, RackNotEmpty, Completed }

        public sealed class Move
        {
            public long Minute { get; }
            public Action Kind { get; }
            public string RackId { get; }
            public IReadOnlyList<string> Windows { get; }

            // Delivery manifest, one ID for unloading, no IDs for collection.
            public Move(long minute, Action kind, string rackId, params string[] windows)
            {
                Minute = minute;
                Kind = kind;
                RackId = rackId;
                Windows = windows == null ? null : Array.AsReadOnly((string[])windows.Clone());
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public int? FailedIndex { get; }
            public Move FailedMove { get; }
            public IReadOnlyDictionary<string, string[]> Yard { get; }
            public IReadOnlyList<string> EmptyRacks { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, int? index = null,
                Move move = null, SortedDictionary<string, SortedSet<string>> yard = null)
            {
                Fit = fit;
                Status = status;
                FailedIndex = index;
                FailedMove = move;
                if (yard == null) return;

                Yard = yard.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.Ordinal);
                EmptyRacks = yard.Where(pair => pair.Value.Count == 0).Select(pair => pair.Key).ToArray();
            }
        }

        // Zero-based index. Equal minutes preserve input order. IDs are unique per replay.
        public static Result Replay(CargoFit.Feature? declared, IReadOnlyList<Move> moves)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return new Result(fit, Outcome.NoPlan);
            if (moves == null) return new Result(fit, Outcome.InvalidData);

            var yard = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            var racks = new HashSet<string>(StringComparer.Ordinal);
            var windows = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            for (int i = 0; i < moves.Count; i++)
            {
                Move move = moves[i];
                Result Invalid() => new Result(fit, Outcome.InvalidData, i, move);
                Result Blocked(Outcome reason) => new Result(fit, reason, i, move, yard);

                if (move == null || move.Minute < previous || string.IsNullOrWhiteSpace(move.RackId)
                    || move.Windows == null || move.Windows.Any(string.IsNullOrWhiteSpace))
                    return Invalid();
                previous = move.Minute;

                switch (move.Kind)
                {
                    case Action.Deliver:
                        if (!racks.Add(move.RackId) || move.Windows.Any(id => !windows.Add(id)))
                            return Invalid();
                        yard.Add(move.RackId, new SortedSet<string>(move.Windows, StringComparer.Ordinal));
                        break;
                    case Action.Unload:
                        if (move.Windows.Count != 1) return Invalid();
                        if (!yard.TryGetValue(move.RackId, out var source)) return Blocked(Outcome.RackAbsent);
                        if (!source.Remove(move.Windows[0])) return Blocked(Outcome.WindowAbsent);
                        break;
                    case Action.Collect:
                        if (move.Windows.Count != 0) return Invalid();
                        if (!yard.TryGetValue(move.RackId, out var rack)) return Blocked(Outcome.RackAbsent);
                        if (rack.Count != 0) return Blocked(Outcome.RackNotEmpty);
                        yard.Remove(move.RackId);
                        break;
                    default:
                        return Invalid();
                }
            }
            return new Result(fit, Outcome.Completed, yard: yard);
        }
    }
}
