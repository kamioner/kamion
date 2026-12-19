using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryRunReturn
    {
        public enum Status { Blocked, InvalidData, Infeasible, Success }

        public sealed class Plan
        {
            public IReadOnlyList<string> LocalIds { get; }
            public IReadOnlyList<(string BranchId, IReadOnlyList<string> CopyIds)> Stops { get; }

            internal Plan(List<string> local, List<(string, IReadOnlyList<string>)> stops)
            {
                LocalIds = local.AsReadOnly();
                Stops = stops.AsReadOnly();
            }
        }

        // Each copy appears once, in return order. A known owner outside the
        // itinerary makes the whole route infeasible. Local copies need no stop.
        public static (CargoFit.Verdict Fit, Status State, Plan Result) Build(
            CargoFit.Feature? declared, string localId, IReadOnlyList<string> branches,
            IReadOnlyList<string> visits, IReadOnlyList<(string CopyId, string OwnerId)> returns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.Blocked, null);

            if (!ValidId(localId) || branches == null || visits == null || returns == null)
                return (fit, Status.InvalidData, null);

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in branches)
                if (!ValidId(id) || !known.Add(id))
                    return (fit, Status.InvalidData, null);

            if (!known.Contains(localId))
                return (fit, Status.InvalidData, null);

            var scheduled = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in visits)
                if (!known.Contains(id) || !scheduled.Add(id))
                    return (fit, Status.InvalidData, null);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var local = new List<string>();
            var groups = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var (copy, owner) in returns)
            {
                if (!ValidId(copy) || !seen.Add(copy) || !known.Contains(owner))
                    return (fit, Status.InvalidData, null);

                if (owner == localId)
                    local.Add(copy);
                else
                {
                    if (!groups.TryGetValue(owner, out var ids))
                        groups.Add(owner, ids = new List<string>());
                    ids.Add(copy);
                }
            }

            var stops = new List<(string, IReadOnlyList<string>)>();
            foreach (var id in visits)
                if (groups.TryGetValue(id, out var ids))
                    stops.Add((id, ids.AsReadOnly()));

            if (stops.Count != groups.Count)
                return (fit, Status.Infeasible, null);

            return (fit, Status.Success, new Plan(local, stops));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
