using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FencingInspection
    {
        public enum Condition { Approved = 1, Damaged = 2 }

        public sealed class Report
        {
            public IReadOnlyList<string> Approved { get; }
            public IReadOnlyList<string> Damaged { get; }
            public IReadOnlyList<string> Unchecked { get; }

            internal Report(List<string> approved, List<string> damaged, List<string> uncheckedIds)
            {
                Approved = approved.AsReadOnly();
                Damaged = damaged.AsReadOnly();
                Unchecked = uncheckedIds.AsReadOnly();
            }
        }

        // History order determines the last observation. Null state means never inspected.
        public static (CargoFit.Verdict Status, Report Result) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<string> manifest,
            IReadOnlyList<(string Id, Condition Outcome)> history)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (history == null) throw new ArgumentNullException(nameof(history));

            var states = new SortedDictionary<string, Condition?>(StringComparer.Ordinal);
            foreach (var id in manifest)
            {
                if (string.IsNullOrWhiteSpace(id) || states.ContainsKey(id))
                    throw new ArgumentException("Expected unique nonblank panel IDs.", nameof(manifest));
                states.Add(id, null);
            }

            foreach (var entry in history)
            {
                if (entry.Id == null || !states.ContainsKey(entry.Id))
                    throw new ArgumentException($"Panel outside manifest: {entry.Id}", nameof(history));
                if (entry.Outcome != Condition.Approved && entry.Outcome != Condition.Damaged)
                    throw new ArgumentOutOfRangeException(nameof(history), entry.Outcome, "Invalid condition.");
                states[entry.Id] = entry.Outcome;
            }

            var approved = new List<string>();
            var damaged = new List<string>();
            var uncheckedIds = new List<string>();
            foreach (var panel in states)
            {
                if (panel.Value == Condition.Approved) approved.Add(panel.Key);
                else if (panel.Value == Condition.Damaged) damaged.Add(panel.Key);
                else uncheckedIds.Add(panel.Key);
            }
            return (fit.Status, new Report(approved, damaged, uncheckedIds));
        }
    }
}
