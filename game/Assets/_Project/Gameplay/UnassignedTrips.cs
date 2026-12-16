using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class UnassignedTrips
    {
        public enum Reason { MissingEntry, BlankBranchId }

        // Snapshot and branch assignments must belong to the same company.
        public static IReadOnlyList<(Guid TripId, Reason Reason)> Find(
            DeliveryLedger.Snapshot snapshot, IReadOnlyDictionary<string, string> branchByDefinition)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (branchByDefinition == null) throw new ArgumentNullException(nameof(branchByDefinition));

            var trips = new List<(Guid, Reason)>();
            foreach (var delivery in snapshot.Deliveries)
            {
                if (!branchByDefinition.TryGetValue(delivery.DefinitionId, out var branchId))
                    trips.Add((delivery.Id, Reason.MissingEntry));
                else if (string.IsNullOrWhiteSpace(branchId))
                    trips.Add((delivery.Id, Reason.BlankBranchId));
            }
            return trips;
        }
    }
}
