using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class WindowRackReceipt
    {
        public enum Decision { Accepted = 1, Refused = 2 }

        public sealed class Plan
        {
            public IReadOnlyList<string> Accepted { get; }
            public IReadOnlyList<string> Refused { get; }
            public IReadOnlyList<string> Undecided { get; }
            public IReadOnlyList<string> Returns => Refused;

            internal Plan(List<string> accepted, List<string> refused, List<string> undecided)
            {
                Accepted = accepted.AsReadOnly();
                Refused = refused.AsReadOnly();
                Undecided = undecided.AsReadOnly();
            }
        }

        // Journal order determines corrections. Only the final lists use ordinal ID order.
        public static (CargoFit.Verdict Status, Plan Plan) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<string> manifest,
            IReadOnlyList<(string Id, Decision Decision)> journal)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (journal == null) throw new ArgumentNullException(nameof(journal));

            var states = new SortedDictionary<string, Decision?>(StringComparer.Ordinal);
            foreach (string id in manifest)
            {
                if (string.IsNullOrWhiteSpace(id))
                    throw new ArgumentException("Missing window ID.", nameof(manifest));
                if (states.ContainsKey(id))
                    throw new ArgumentException($"Duplicate window ID: {id}", nameof(manifest));
                states.Add(id, null);
            }

            foreach (var entry in journal)
            {
                if (string.IsNullOrWhiteSpace(entry.Id) || !states.ContainsKey(entry.Id))
                    throw new ArgumentException($"Invalid window ID: {entry.Id}", nameof(journal));
                if (entry.Decision != Decision.Accepted && entry.Decision != Decision.Refused)
                    throw new ArgumentOutOfRangeException(nameof(journal), entry.Decision, "Invalid decision.");
                states[entry.Id] = entry.Decision;
            }

            var accepted = new List<string>();
            var refused = new List<string>();
            var undecided = new List<string>();
            foreach (var state in states)
            {
                if (state.Value == Decision.Accepted) accepted.Add(state.Key);
                else if (state.Value == Decision.Refused) refused.Add(state.Key);
                else undecided.Add(state.Key);
            }
            return (fit.Status, new Plan(accepted, refused, undecided));
        }
    }
}
