using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferLink
    {
        public readonly struct Assignment
        {
            public readonly string ShipmentId;
            public readonly string TripId;

            public Assignment(string shipmentId, string tripId)
            {
                ShipmentId = shipmentId;
                TripId = tripId;
            }
        }

        public enum LinkState { Unassigned, Assigned, Conflict }

        public readonly struct Row
        {
            public readonly string ShipmentId;
            public readonly IReadOnlyList<string> TripIds;
            public LinkState State => TripIds.Count == 0 ? LinkState.Unassigned :
                TripIds.Count == 1 ? LinkState.Assigned : LinkState.Conflict;
            public string TripId => State == LinkState.Assigned ? TripIds[0] : null;

            internal Row(string shipmentId, SortedSet<string> trips)
            {
                ShipmentId = shipmentId;
                TripIds = new List<string>(trips).AsReadOnly();
            }
        }

        // Preserve manifest order. Assignments for other arrivals contribute no rows.
        public static (CargoFit.Verdict Status, IReadOnlyList<Row> Rows) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<string> manifest,
            IReadOnlyList<Assignment> assignments)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<Row>());

            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (assignments == null) throw new ArgumentNullException(nameof(assignments));

            var index = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (var id in manifest)
            {
                if (string.IsNullOrWhiteSpace(id) || index.ContainsKey(id))
                    throw new ArgumentException("Expected unique nonblank shipment IDs.", nameof(manifest));
                index.Add(id, new SortedSet<string>(StringComparer.Ordinal));
            }

            foreach (var pair in assignments)
            {
                if (string.IsNullOrWhiteSpace(pair.ShipmentId) || string.IsNullOrWhiteSpace(pair.TripId))
                    throw new ArgumentException("Expected nonblank shipment and trip IDs.", nameof(assignments));
                if (index.TryGetValue(pair.ShipmentId, out var trips))
                    trips.Add(pair.TripId);
            }

            var rows = new List<Row>();
            foreach (var id in manifest)
                rows.Add(new Row(id, index[id]));
            return (status, rows.AsReadOnly());
        }
    }
}
