using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishRearUnload
    {
        public enum Status { NotEvaluated, InvalidData, Infeasible, Success }

        public sealed class Row
        {
            public readonly string Id;
            public readonly string[] FromDoors;

            public Row(string id, params string[] fromDoors)
            {
                Id = id;
                FromDoors = fromDoors;
            }
        }

        public sealed class Stop
        {
            public readonly string Id;
            public readonly string[] Requested;

            public Stop(string id, params string[] requested)
            {
                Id = id;
                Requested = requested;
            }
        }

        public sealed class Visit
        {
            public readonly string StopId;
            public readonly string[] Temporary;
            public readonly string[] Delivered;

            internal Visit(string id, List<string> temporary, List<string> delivered)
            {
                StopId = id;
                Temporary = temporary.ToArray();
                Delivered = delivered.ToArray();
            }
        }

        public sealed class Plan
        {
            public readonly Visit[] Visits;
            public readonly Row[] Remaining;

            internal Plan(Visit[] visits, Row[] remaining)
            {
                Visits = visits;
                Remaining = remaining;
            }
        }

        // Each stop is a distinct event. Unrequested crates stay on board.
        public static (CargoFit.Verdict Fit, Status State, Plan Result) Evaluate(
            CargoFit.Feature? declared, Row[] rows, Stop[] stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.NotEvaluated, null);

            if (rows == null || stops == null)
                return (fit, Status.InvalidData, null);

            var load = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            var stock = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.Id) ||
                    load.ContainsKey(row.Id) || row.FromDoors == null)
                    return (fit, Status.InvalidData, null);
                foreach (var id in row.FromDoors)
                    if (string.IsNullOrWhiteSpace(id) || !stock.Add(id))
                        return (fit, Status.InvalidData, null);
                load.Add(row.Id, new List<string>(row.FromDoors));
            }

            var stopIds = new HashSet<string>(StringComparer.Ordinal);
            var destination = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var stop in stops)
            {
                if (stop == null || string.IsNullOrWhiteSpace(stop.Id) ||
                    !stopIds.Add(stop.Id) || stop.Requested == null)
                    return (fit, Status.InvalidData, null);
                foreach (var id in stop.Requested)
                {
                    if (string.IsNullOrWhiteSpace(id) || destination.ContainsKey(id))
                        return (fit, Status.InvalidData, null);
                    destination.Add(id, stop.Id);
                }
            }

            if (!stock.IsSupersetOf(destination.Keys))
                return (fit, Status.Infeasible, null);

            var visits = new Visit[stops.Length];
            for (int i = 0; i < stops.Length; i++)
            {
                string stopId = stops[i].Id;
                bool Due(string id) => destination.TryGetValue(id, out var target) && target == stopId;
                var temporary = new List<string>();
                var delivered = new List<string>();
                foreach (var row in load.Values)
                {
                    // One pass from the doors to the deepest delivery shares all blockers.
                    int last = row.FindLastIndex(Due);
                    if (last < 0) continue;
                    for (int j = 0; j <= last; j++)
                    {
                        string id = row[j];
                        (Due(id) ? delivered : temporary).Add(id);
                    }
                    // Stable removal leaves the reloaded crates in their original order.
                    row.RemoveAll(Due);
                }
                visits[i] = new Visit(stopId, temporary, delivered);
            }

            var remaining = new List<Row>();
            foreach (var row in load)
                remaining.Add(new Row(row.Key, row.Value.ToArray()));
            return (fit, Status.Success, new Plan(visits, remaining.ToArray()));
        }
    }
}
