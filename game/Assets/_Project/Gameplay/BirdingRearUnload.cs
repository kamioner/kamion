using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BirdingRearUnload
    {
        public enum Outcome { NotEvaluated, InvalidData, Infeasible, Success }

        public readonly struct Row
        {
            public readonly string Id;
            // First crate is closest to the rear doors.
            public readonly string[] Crates;

            public Row(string id, params string[] crates)
            {
                Id = id;
                Crates = crates;
            }
        }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly string[] Deliveries;

            public Stop(string id, params string[] deliveries)
            {
                Id = id;
                Deliveries = deliveries;
            }
        }

        public sealed class Visit
        {
            public readonly string StopId;
            public readonly string[] Temporary;
            public readonly string[] Delivered;

            internal Visit(string stopId, List<string> temporary, List<string> delivered)
            {
                StopId = stopId;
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

        public static (CargoFit.Verdict Fit, Outcome Status, Plan Result) Calculate(
            CargoFit.Feature? declared, Row[] rows, Stop[] stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, null);
            if (rows == null || stops == null)
                return (fit, Outcome.InvalidData, null);

            var cargo = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            var loaded = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.Id) || cargo.ContainsKey(row.Id) || row.Crates == null)
                    return (fit, Outcome.InvalidData, null);
                foreach (var id in row.Crates)
                    if (string.IsNullOrWhiteSpace(id) || !loaded.Add(id))
                        return (fit, Outcome.InvalidData, null);
                cargo.Add(row.Id, new List<string>(row.Crates));
            }

            var stopIds = new HashSet<string>(StringComparer.Ordinal);
            var requested = new HashSet<string>(StringComparer.Ordinal);
            var due = new HashSet<string>(StringComparer.Ordinal);
            bool feasible = true;
            foreach (var stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || !stopIds.Add(stop.Id) || stop.Deliveries == null)
                    return (fit, Outcome.InvalidData, null);
                due.Clear();
                foreach (var id in stop.Deliveries)
                {
                    if (!loaded.Contains(id) || !due.Add(id))
                        return (fit, Outcome.InvalidData, null);
                    if (!requested.Add(id))
                        feasible = false; // Another visit already needs this crate.
                }
            }
            if (!feasible)
                return (fit, Outcome.Infeasible, null);

            var visits = new Visit[stops.Length];
            for (int i = 0; i < stops.Length; i++)
            {
                due.Clear();
                due.UnionWith(stops[i].Deliveries);
                var temporary = new List<string>();
                var delivered = new List<string>();
                foreach (var row in cargo.Values)
                {
                    // Handle the shared prefix once. Stable removal restores every blocker.
                    int last = row.FindLastIndex(due.Contains);
                    if (last < 0) continue;
                    for (int j = 0; j <= last; j++)
                    {
                        string id = row[j];
                        if (due.Contains(id)) delivered.Add(id);
                        else temporary.Add(id);
                    }
                    row.RemoveAll(due.Contains);
                }
                visits[i] = new Visit(stops[i].Id, temporary, delivered);
            }

            var remaining = new Row[rows.Length];
            int index = 0;
            foreach (var row in cargo)
                remaining[index++] = new Row(row.Key, row.Value.ToArray());
            return (fit, Outcome.Success, new Plan(visits, remaining));
        }
    }
}
