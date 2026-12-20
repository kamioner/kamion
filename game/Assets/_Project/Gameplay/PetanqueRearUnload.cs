using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PetanqueRearUnload
    {
        public enum Outcome { FitBlocked, InvalidData, Infeasible, Success }

        public sealed class Unload
        {
            public string StopId { get; }
            public IReadOnlyList<string> Temporary { get; }
            public IReadOnlyList<string> Delivered { get; }

            internal Unload(string stopId, List<string> temporary, List<string> delivered)
            {
                StopId = stopId;
                Temporary = temporary.AsReadOnly();
                Delivered = delivered.AsReadOnly();
            }
        }

        // Each row starts at the doors. Requests may cover only part of the load.
        // A valid request for a pallet absent from the trailer is infeasible.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Unload> Stops) Plan(
            CargoFit.Feature? declared, IReadOnlyDictionary<string, string[]> rows,
            IReadOnlyList<(string StopId, string[] Pallets)> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.FitBlocked, null);
            if (rows == null || route == null)
                return (fit, Outcome.InvalidData, null);

            var load = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            var aboard = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.Key) || row.Value == null || load.ContainsKey(row.Key))
                    return (fit, Outcome.InvalidData, null);
                foreach (string id in row.Value)
                    if (string.IsNullOrWhiteSpace(id) || !aboard.Add(id))
                        return (fit, Outcome.InvalidData, null);
                load.Add(row.Key, new List<string>(row.Value));
            }

            var stops = new HashSet<string>(StringComparer.Ordinal);
            var destination = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var stop in route)
            {
                if (string.IsNullOrWhiteSpace(stop.StopId) || !stops.Add(stop.StopId) || stop.Pallets == null)
                    return (fit, Outcome.InvalidData, null);
                foreach (string id in stop.Pallets)
                {
                    if (string.IsNullOrWhiteSpace(id) || destination.ContainsKey(id))
                        return (fit, Outcome.InvalidData, null);
                    destination.Add(id, stop.StopId);
                }
            }
            if (!aboard.IsSupersetOf(destination.Keys))
                return (fit, Outcome.Infeasible, null);

            var result = new List<Unload>();
            foreach (var stop in route)
            {
                bool Due(string id) => destination.TryGetValue(id, out string target) && target == stop.StopId;
                var temporary = new List<string>();
                var delivered = new List<string>();
                foreach (var row in load.Values)
                {
                    // Open the prefix only once, up to the deepest delivery.
                    int last = row.FindLastIndex(Due);
                    if (last < 0) continue;
                    for (int i = 0; i <= last; i++)
                    {
                        string id = row[i];
                        if (Due(id)) delivered.Add(id);
                        else temporary.Add(id);
                    }
                    row.RemoveAll(Due); // Stable removal restores every blocker in place.
                }
                result.Add(new Unload(stop.StopId, temporary, delivered));
            }
            return (fit, Outcome.Success, result.AsReadOnly());
        }
    }
}
