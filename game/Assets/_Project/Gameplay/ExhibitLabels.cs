using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ExhibitLabels
    {
        public enum Outcome { Skipped, InvalidInput, NoSolution, Complete }

        public readonly struct Label
        {
            public readonly string Id;
            public readonly string Exhibit;
            public readonly string Language;
            public readonly int Revision;
            public readonly bool Approved;
            public readonly bool Available;

            public Label(string id, string exhibit, string language, int revision,
                bool approved, bool available)
            {
                Id = id;
                Exhibit = exhibit;
                Language = language;
                Revision = revision;
                Approved = approved;
                Available = available;
            }
        }

        // Each required pair occurs once. Both output lists follow request order.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Label> Selected,
            IReadOnlyList<(string Exhibit, string Language)> Missing) Select(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Exhibit, string Language)> required,
            IReadOnlyList<Label> labels)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var empty = Array.Empty<Label>();
            var noPairs = Array.Empty<(string, string)>();
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Skipped, empty, noPairs);

            if (required == null || required.Count <= 0 || labels == null || labels.Count < 0)
                return (fit, Outcome.InvalidInput, empty, noPairs);

            var best = new Dictionary<(string, string), Label?>();
            foreach (var pair in required)
            {
                if (string.IsNullOrWhiteSpace(pair.Exhibit) || string.IsNullOrWhiteSpace(pair.Language)
                    || best.ContainsKey(pair))
                    return (fit, Outcome.InvalidInput, empty, noPairs);
                best.Add(pair, null);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var label in labels)
            {
                if (string.IsNullOrWhiteSpace(label.Id) || string.IsNullOrWhiteSpace(label.Exhibit)
                    || string.IsNullOrWhiteSpace(label.Language) || label.Revision < 0 || !ids.Add(label.Id))
                    return (fit, Outcome.InvalidInput, empty, noPairs);

                var key = (label.Exhibit, label.Language);
                if (!label.Approved || !label.Available || !best.TryGetValue(key, out var current))
                    continue;

                // Compare directly so even the highest revision needs no arithmetic.
                if (!current.HasValue || label.Revision > current.Value.Revision ||
                    (label.Revision == current.Value.Revision &&
                     string.CompareOrdinal(label.Id, current.Value.Id) < 0))
                    best[key] = label;
            }

            var selected = new List<Label>();
            var missing = new List<(string, string)>();
            foreach (var pair in required)
            {
                var match = best[pair];
                if (match.HasValue) selected.Add(match.Value);
                else missing.Add(pair);
            }

            return (fit, missing.Count == 0 ? Outcome.Complete : Outcome.NoSolution,
                selected.AsReadOnly(), missing.AsReadOnly());
        }
    }
}
