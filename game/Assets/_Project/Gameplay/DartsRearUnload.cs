using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DartsRearUnload
    {
        public enum Outcome { EquipmentRejected, InvalidData, Infeasible, Success }

        public sealed class Stop
        {
            public string Venue { get; }
            public IReadOnlyList<string> Temporary { get; }
            public IReadOnlyList<string> Delivered { get; }

            internal Stop(string venue, List<string> temporary, List<string> delivered)
            {
                Venue = venue;
                Temporary = temporary.AsReadOnly();
                Delivered = delivered.AsReadOnly();
            }
        }

        // Each row starts at the doors. A venue receives its entire load on first visit.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Stop> Stops) Plan(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, IReadOnlyList<(string Id, string Venue)> Pallets)> rows,
            IReadOnlyList<string> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.EquipmentRejected, null);
            if (rows == null || route == null)
                return (fit, Outcome.InvalidData, null);

            var venues = new HashSet<string>(StringComparer.Ordinal);
            foreach (string venue in route)
            {
                if (string.IsNullOrWhiteSpace(venue))
                    return (fit, Outcome.InvalidData, null);
                venues.Add(venue);
            }

            var load = new SortedDictionary<string, List<(string Id, string Venue)>>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool unreachable = false;
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.Id) || load.ContainsKey(row.Id) || row.Pallets == null)
                    return (fit, Outcome.InvalidData, null);

                var copy = new List<(string Id, string Venue)>();
                foreach (var pallet in row.Pallets)
                {
                    if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                        string.IsNullOrWhiteSpace(pallet.Venue))
                        return (fit, Outcome.InvalidData, null);
                    if (!venues.Contains(pallet.Venue)) unreachable = true;
                    copy.Add(pallet);
                }
                load.Add(row.Id, copy);
            }
            if (unreachable)
                return (fit, Outcome.Infeasible, null);

            var stops = new List<Stop>();
            foreach (string venue in route)
            {
                var temporary = new List<string>();
                var delivered = new List<string>();
                foreach (var row in load.Values)
                {
                    // One pass through the exposed prefix counts shared blockers once.
                    int last = row.FindLastIndex(p => p.Venue == venue);
                    if (last < 0) continue;
                    for (int i = 0; i <= last; i++)
                    {
                        var pallet = row[i];
                        (pallet.Venue == venue ? delivered : temporary).Add(pallet.Id);
                    }
                    // Stable removal leaves the blockers in their original order.
                    row.RemoveAll(p => p.Venue == venue);
                }
                stops.Add(new Stop(venue, temporary, delivered));
            }
            return (fit, Outcome.Success, stops.AsReadOnly());
        }
    }
}
