using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class FossilTourSeals
    {
        public enum ActionKind { Inspect, Replace }
        public enum Outcome { Complete, InvalidData, NumberMismatch, NumberReused }

        public sealed class Result
        {
            public Outcome Status { get; }
            // Zero-based event index on failure, event count on success, null for invalid dispatch/input.
            public int? Position { get; }
            public IReadOnlyDictionary<string, string> Current { get; }

            internal Result(Outcome status, int? position, SortedDictionary<string, string> current)
            {
                Status = status;
                Position = position;
                Current = current == null ? null : new ReadOnlyDictionary<string, string>(current);
            }
        }

        public static (CargoFit.Verdict Fit, Result Operation) Replay(
            CargoFit.Feature? declared,
            IReadOnlyList<(string CrateId, string Number)> dispatch,
            IReadOnlyList<(string CrateId, ActionKind Kind, string OldNumber, string NewNumber)> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);

            if (dispatch == null || dispatch.Count == 0 || events == null)
                return (fit, new Result(Outcome.InvalidData, null, null));

            var current = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var used = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in dispatch)
            {
                if (string.IsNullOrWhiteSpace(item.CrateId) || string.IsNullOrWhiteSpace(item.Number) ||
                    current.ContainsKey(item.CrateId) || !used.Add(item.Number))
                    return (fit, new Result(Outcome.InvalidData, null, null));
                current.Add(item.CrateId, item.Number);
            }

            // Read only the accepted prefix and the first rejected event.
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                if (string.IsNullOrWhiteSpace(e.CrateId) || !current.TryGetValue(e.CrateId, out var number) ||
                    string.IsNullOrWhiteSpace(e.OldNumber) ||
                    (e.Kind != ActionKind.Inspect && e.Kind != ActionKind.Replace) ||
                    (e.Kind == ActionKind.Inspect && e.NewNumber != null) ||
                    (e.Kind == ActionKind.Replace && string.IsNullOrWhiteSpace(e.NewNumber)))
                    return (fit, new Result(Outcome.InvalidData, i, current));

                if (number != e.OldNumber)
                    return (fit, new Result(Outcome.NumberMismatch, i, current));

                if (e.Kind == ActionKind.Replace)
                {
                    if (!used.Add(e.NewNumber))
                        return (fit, new Result(Outcome.NumberReused, i, current));
                    current[e.CrateId] = e.NewNumber;
                }
            }
            return (fit, new Result(Outcome.Complete, events.Count, current));
        }
    }
}
