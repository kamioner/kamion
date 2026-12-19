using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailExpoLoan
    {
        public enum ActionKind { Issue, Return }

        public readonly struct Move
        {
            public readonly string ModelId;
            public readonly string HallId;
            public readonly ActionKind Kind;

            public Move(string modelId, string hallId, ActionKind kind)
            {
                ModelId = modelId;
                HallId = hallId;
                Kind = kind;
            }
        }

        public sealed class Report
        {
            // Zero-based input index. A null actual hall means the model is at base.
            public IReadOnlyList<(int Index, Move Attempt, string ActualHall)> Errors { get; }
            public IReadOnlyDictionary<string, IReadOnlyList<string>> Pickups { get; }

            internal Report(List<(int, Move, string)> errors,
                SortedDictionary<string, IReadOnlyList<string>> pickups)
            {
                Errors = errors.AsReadOnly();
                Pickups = pickups;
            }
        }

        // All models start at base. Input order is authoritative, including repeated moves.
        // Invalid scenario data raises ArgumentException. A location conflict rejects only that move.
        public static (CargoFit.Verdict Status, Report Result) Replay(
            CargoFit.Feature? declared, IReadOnlyList<string> modelIds,
            IReadOnlyList<string> hallIds, IReadOnlyList<Move> moves)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (moves == null) throw new ArgumentNullException(nameof(moves));
            var locations = Definitions<string>(modelIds, nameof(modelIds));
            var halls = Definitions<List<string>>(hallIds, nameof(hallIds));
            var errors = new List<(int, Move, string)>();
            for (int i = 0; i < moves.Count; i++)
            {
                Move move = moves[i];
                if (move.ModelId == null || !locations.TryGetValue(move.ModelId, out string actual) ||
                    move.HallId == null || !halls.ContainsKey(move.HallId) ||
                    (move.Kind != ActionKind.Issue && move.Kind != ActionKind.Return))
                    throw new ArgumentException($"Invalid reference or action at index {i}.", nameof(moves));

                bool issue = move.Kind == ActionKind.Issue;
                string expected = issue ? null : move.HallId;
                if (actual != expected)
                {
                    errors.Add((i, move, actual));
                    continue;
                }
                locations[move.ModelId] = issue ? move.HallId : null;
            }

            // Sorted model traversal also orders the contents of each non-empty hall.
            foreach (var model in locations)
            {
                if (model.Value == null) continue;
                var list = halls[model.Value] ??= new List<string>();
                list.Add(model.Key);
            }
            var pickups = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            foreach (var hall in halls)
                if (hall.Value != null) pickups.Add(hall.Key, hall.Value.AsReadOnly());
            return (fit.Status, new Report(errors, pickups));
        }

        private static SortedDictionary<string, T> Definitions<T>(IReadOnlyList<string> ids, string name)
            where T : class
        {
            if (ids == null) throw new ArgumentNullException(name);
            var result = new SortedDictionary<string, T>(StringComparer.Ordinal);
            foreach (string id in ids)
            {
                if (string.IsNullOrWhiteSpace(id) || result.ContainsKey(id))
                    throw new ArgumentException("Expected unique, non-blank IDs.", name);
                result.Add(id, null);
            }
            return result;
        }
    }
}
