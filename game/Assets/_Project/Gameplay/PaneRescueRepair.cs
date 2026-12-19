using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescueRepair
    {
        public readonly struct Pane
        {
            public readonly string WindowId;
            public readonly string PaneId;
            // Zero denotes an intact pane. IDs identify panes within a window.
            public readonly long RepairMinutes;

            public Pane(string windowId, string paneId, long repairMinutes)
            {
                WindowId = windowId;
                PaneId = paneId;
                RepairMinutes = repairMinutes;
            }
        }

        public enum Status { InvalidData, NoSolution, Restored }

        public sealed class Plan
        {
            public IReadOnlyList<string> WindowIds { get; }
            public IReadOnlyList<Pane> Repairs { get; }
            public long Minutes { get; }

            internal Plan(List<string> ids, List<Pane> repairs, long minutes)
            {
                WindowIds = ids.AsReadOnly();
                Repairs = repairs.AsReadOnly();
                Minutes = minutes;
            }
        }

        // A blocked course has neither an operation status nor a plan.
        public static (CargoFit.Verdict Fit, Status? Outcome, Plan Result) Select(
            CargoFit.Feature? declared, IReadOnlyList<Pane> panes, long availableMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);
            if (panes == null || availableMinutes < 0)
                return (fit, Status.InvalidData, null);

            var seen = new HashSet<(string, string)>();
            var costs = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var pane in panes)
            {
                if (string.IsNullOrWhiteSpace(pane.WindowId) ||
                    string.IsNullOrWhiteSpace(pane.PaneId) || pane.RepairMinutes < 0 ||
                    !seen.Add((pane.WindowId, pane.PaneId)))
                    return (fit, Status.InvalidData, null);

                if (pane.RepairMinutes == 0) continue;
                costs.TryGetValue(pane.WindowId, out long cost);
                if (pane.RepairMinutes > long.MaxValue - cost)
                    return (fit, Status.InvalidData, null);
                costs[pane.WindowId] = cost + pane.RepairMinutes;
            }

            // Every complete window is worth one. The cheapest k windows minimize
            // time for that count. Only equal costs at the cutoff can tie.
            var candidates = new List<string>(costs.Keys);
            candidates.Sort((a, b) =>
            {
                int order = costs[a].CompareTo(costs[b]);
                return order != 0 ? order : string.CompareOrdinal(a, b);
            });

            long used = 0;
            var ids = new List<string>();
            foreach (string id in candidates)
            {
                if (costs[id] > availableMinutes - used) break;
                used += costs[id];
                ids.Add(id);
            }
            if (ids.Count == 0) return (fit, Status.NoSolution, null);

            ids.Sort(StringComparer.Ordinal);
            var selected = new HashSet<string>(ids, StringComparer.Ordinal);
            var repairs = new List<Pane>();
            foreach (var pane in panes)
                if (pane.RepairMinutes > 0 && selected.Contains(pane.WindowId))
                    repairs.Add(pane);

            return (fit, Status.Restored, new Plan(ids, repairs, used));
        }
    }
}
