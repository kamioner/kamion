using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuppetRearUnload
    {
        public enum Outcome { FitRejected, InvalidData, Infeasible, Success }

        // Crates are listed from the rear doors in a row, and as a set at a stop.
        public sealed class Row
        {
            public string Id { get; }
            public IReadOnlyList<string> Crates { get; }
            public Row(string id, params string[] crates) { Id = id; Crates = crates; }
        }

        public sealed class Stop
        {
            public string Id { get; }
            public IReadOnlyList<string> Deliveries { get; }
            public Stop(string id, params string[] deliveries) { Id = id; Deliveries = deliveries; }
        }

        public sealed class Step
        {
            public string StopId { get; }
            public IReadOnlyList<string> Blockers { get; }

            internal Step(string stopId, List<string> blockers)
            {
                StopId = stopId;
                Blockers = blockers.AsReadOnly();
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Step> Stops { get; }
            public IReadOnlyList<Row> Remaining { get; }
            public long TemporaryCount { get; }

            internal Plan(List<Step> stops, List<Row> remaining, long total)
            {
                Stops = stops.AsReadOnly();
                Remaining = remaining.AsReadOnly();
                TemporaryCount = total;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, Plan Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<Row> rows, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.FitRejected, null);

            var invalid = (fit, Outcome.InvalidData, (Plan)null);
            if (rows == null || stops == null) return invalid;

            var cargo = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.Id) ||
                    cargo.ContainsKey(row.Id) || row.Crates == null) return invalid;
                foreach (string id in row.Crates)
                    if (string.IsNullOrWhiteSpace(id) || !ids.Add(id)) return invalid;
                cargo.Add(row.Id, new List<string>(row.Crates));
            }

            var visits = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stop in stops)
            {
                if (stop == null || string.IsNullOrWhiteSpace(stop.Id) ||
                    !visits.Add(stop.Id) || stop.Deliveries == null) return invalid;
                var unique = new HashSet<string>(StringComparer.Ordinal);
                foreach (string id in stop.Deliveries)
                    if (!ids.Contains(id) || !unique.Add(id)) return invalid;
            }

            var steps = new List<Step>();
            long total = 0;
            foreach (var stop in stops)
            {
                var due = new HashSet<string>(stop.Deliveries, StringComparer.Ordinal);
                foreach (string id in due)
                    if (!ids.Remove(id)) return (fit, Outcome.Infeasible, null);

                var blockers = new List<string>();
                foreach (var row in cargo.Values)
                {
                    // One pass through the accessible prefix covers all deliveries in this row.
                    int last = row.FindLastIndex(due.Contains);
                    if (last < 0) continue;
                    for (int i = 0; i < last; i++)
                        if (!due.Contains(row[i])) blockers.Add(row[i]);
                    row.RemoveAll(due.Contains);
                }
                total = checked(total + blockers.Count);
                steps.Add(new Step(stop.Id, blockers));
            }

            var remaining = new List<Row>();
            foreach (var row in cargo)
                remaining.Add(new Row(row.Key, row.Value.ToArray()));
            return (fit, Outcome.Success, new Plan(steps, remaining, total));
        }
    }
}
