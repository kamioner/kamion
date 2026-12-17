using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BikeUnloadOrder
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Clear, Reload }

        // Unique stop IDs in route order. Rack IDs are unique in the row, nearest door first.
        public static (Outcome Status, string StopId, IReadOnlyList<string> Blockers) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> stops,
            IReadOnlyList<(string Id, string StopId)> row)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            var empty = Array.Empty<string>();
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null, empty);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null, empty);
            if (stops == null || row == null) return (Outcome.InvalidInput, null, empty);

            var last = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop) || last.ContainsKey(stop))
                    return (Outcome.InvalidInput, null, empty);
                last.Add(stop, -1);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool missingStop = false;
            for (int i = 0; i < row.Count; i++)
            {
                var rack = row[i];
                if (string.IsNullOrWhiteSpace(rack.Id) || string.IsNullOrWhiteSpace(rack.StopId)
                    || !ids.Add(rack.Id))
                    return (Outcome.InvalidInput, null, empty);
                if (last.ContainsKey(rack.StopId)) last[rack.StopId] = i;
                else missingStop = true;
            }
            if (missingStop) return (Outcome.NoSolution, null, empty);

            // Until the first obstruction, unloaded racks always form a contiguous prefix.
            int door = 0;
            var blockers = new List<string>();
            foreach (string stop in stops)
            {
                int end = last[stop];
                while (door <= end)
                {
                    var rack = row[door++];
                    if (rack.StopId != stop) blockers.Add(rack.Id);
                }
                if (blockers.Count != 0) return (Outcome.Reload, stop, blockers);
            }
            return (Outcome.Clear, null, empty);
        }
    }
}
