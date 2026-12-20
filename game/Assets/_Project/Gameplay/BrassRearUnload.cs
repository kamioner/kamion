using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BrassRearUnload
    {
        public enum Outcome { NotChecked, InvalidData, Infeasible, Success }

        public sealed class Row
        {
            public readonly string Id;
            public readonly string[] FromDoor;

            public Row(string id, params string[] fromDoor)
            {
                Id = id;
                FromDoor = fromDoor;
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
            public readonly IReadOnlyList<string> Temporary;
            public readonly IReadOnlyList<string> Delivered;

            internal Visit(string stopId, List<string> temporary, List<string> delivered)
            {
                StopId = stopId;
                Temporary = temporary.AsReadOnly();
                Delivered = delivered.AsReadOnly();
            }
        }

        private static bool AddId(HashSet<string> ids, string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim() && ids.Add(id);

        // Each stop is a distinct event. Unrequested pallets stay on board.
        public static (CargoFit.Verdict Fit, Outcome Status, Visit[] Visits, Row[] Remaining)
            Plan(CargoFit.Feature? declared, Row[] rows, Stop[] stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotChecked, null, null);

            var invalid = (fit, Outcome.InvalidData, (Visit[])null, (Row[])null);
            if (rows == null || stops == null)
                return invalid;

            var cargo = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            var loaded = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.Id) || row.Id != row.Id.Trim() ||
                    cargo.ContainsKey(row.Id) || row.FromDoor == null)
                    return invalid;
                foreach (var id in row.FromDoor)
                    if (!AddId(loaded, id))
                        return invalid;
                cargo.Add(row.Id, new List<string>(row.FromDoor));
            }

            var events = new HashSet<string>(StringComparer.Ordinal);
            var requested = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stop in stops)
            {
                if (stop == null || !AddId(events, stop.Id) || stop.Requested == null)
                    return invalid;
                foreach (var id in stop.Requested)
                    if (!AddId(requested, id))
                        return invalid;
            }
            if (!requested.IsSubsetOf(loaded))
                return (fit, Outcome.Infeasible, null, null);

            var visits = new Visit[stops.Length];
            for (int i = 0; i < stops.Length; i++)
            {
                var stop = stops[i];
                var due = new HashSet<string>(stop.Requested, StringComparer.Ordinal);
                var temporary = new List<string>();
                var delivered = new List<string>();
                foreach (var row in cargo.Values)
                {
                    // One door-to-depth pass counts shared blockers once. Stable removal
                    // leaves them in the same order as putting them back in reverse.
                    int last = row.FindLastIndex(due.Contains);
                    if (last < 0)
                        continue;
                    for (int j = 0; j <= last; j++)
                    {
                        string id = row[j];
                        (due.Contains(id) ? delivered : temporary).Add(id);
                    }
                    row.RemoveAll(due.Contains);
                }
                visits[i] = new Visit(stop.Id, temporary, delivered);
            }

            var remaining = new Row[rows.Length];
            int index = 0;
            foreach (var pair in cargo)
                remaining[index++] = new Row(pair.Key, pair.Value.ToArray());
            return (fit, Outcome.Success, visits, remaining);
        }
    }
}
