using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlassArtRemake
    {
        public enum Condition { Accepted, Damaged }

        public sealed class Group
        {
            public string PatternId { get; }
            public IReadOnlyList<string> PaneIds { get; }
            public int Count => PaneIds.Count;

            internal Group(string patternId, List<string> ids)
            {
                PatternId = patternId;
                PaneIds = ids.AsReadOnly();
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Group> Remakes { get; }
            public IReadOnlyList<string> Uninspected { get; }
            public bool AllAccepted => Remakes.Count == 0 && Uninspected.Count == 0;

            internal Plan(List<Group> remakes, List<string> uninspected)
            {
                Remakes = remakes.AsReadOnly();
                Uninspected = uninspected.AsReadOnly();
            }
        }

        // Compatible with a null result indicates invalid input.
        public static (CargoFit.Verdict Status, Plan Result) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string PaneId, string PatternId)> manifest,
            IReadOnlyList<(string PaneId, long Minute, Condition State)> history)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible || manifest == null ||
                manifest.Count == 0 || history == null)
                return (status, null);

            var patterns = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var pane in manifest)
            {
                if (string.IsNullOrWhiteSpace(pane.PaneId) ||
                    string.IsNullOrWhiteSpace(pane.PatternId) || patterns.ContainsKey(pane.PaneId))
                    return (status, null);
                patterns.Add(pane.PaneId, pane.PatternId);
            }

            var latest = new Dictionary<string, (long Minute, Condition State)>(StringComparer.Ordinal);
            foreach (var entry in history)
            {
                if (string.IsNullOrWhiteSpace(entry.PaneId) || !patterns.ContainsKey(entry.PaneId) ||
                    entry.Minute < 0 || (entry.State != Condition.Accepted && entry.State != Condition.Damaged))
                    return (status, null);

                // Equal minutes deliberately overwrite in input order.
                if (!latest.TryGetValue(entry.PaneId, out var previous) || entry.Minute >= previous.Minute)
                    latest[entry.PaneId] = (entry.Minute, entry.State);
            }

            var damaged = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            var uninspected = new List<string>();
            foreach (var pane in patterns)
            {
                if (!latest.TryGetValue(pane.Key, out var inspection))
                    uninspected.Add(pane.Key);
                else if (inspection.State == Condition.Damaged)
                {
                    if (!damaged.TryGetValue(pane.Value, out var ids))
                        damaged.Add(pane.Value, ids = new List<string>());
                    ids.Add(pane.Key);
                }
            }

            var groups = new List<Group>();
            foreach (var pair in damaged)
                groups.Add(new Group(pair.Key, pair.Value));
            return (status, new Plan(groups, uninspected));
        }
    }
}
