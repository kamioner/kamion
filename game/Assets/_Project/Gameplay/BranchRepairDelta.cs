using System;
using System.Collections.Generic;
using Reason = Game.Gameplay.UnassignedTrips.Reason;

namespace Game.Gameplay
{
    public sealed class BranchRepairDelta
    {
        public IReadOnlyList<Guid> RecoveredTripIds { get; }
        public IReadOnlyList<(Guid TripId, Reason Before, Reason After)> ReasonChanges { get; }

        private BranchRepairDelta(List<Guid> recovered, List<(Guid, Reason, Reason)> changes)
        {
            RecoveredTripIds = recovered.AsReadOnly();
            ReasonChanges = changes.AsReadOnly();
        }

        // Supply complete Find reports and corresponding trip IDs for one company.
        // Both result lists follow the order of the earlier report.
        public static BranchRepairDelta Compare(
            IReadOnlyList<(Guid TripId, Reason Reason)> before, IEnumerable<Guid> beforeTripIds,
            IReadOnlyList<(Guid TripId, Reason Reason)> after, IEnumerable<Guid> afterTripIds)
        {
            if (before == null) throw new ArgumentNullException(nameof(before));
            if (after == null) throw new ArgumentNullException(nameof(after));
            if (beforeTripIds == null) throw new ArgumentNullException(nameof(beforeTripIds));
            if (afterTripIds == null) throw new ArgumentNullException(nameof(afterTripIds));

            var common = new HashSet<Guid>(beforeTripIds);
            common.IntersectWith(afterTripIds);
            var current = new Dictionary<Guid, Reason>();
            foreach (var trip in after)
                current.Add(trip.TripId, trip.Reason);

            var recovered = new List<Guid>();
            var changes = new List<(Guid, Reason, Reason)>();
            foreach (var trip in before)
            {
                if (!common.Contains(trip.TripId)) continue;
                if (!current.TryGetValue(trip.TripId, out var reason))
                    recovered.Add(trip.TripId);
                else if (reason != trip.Reason)
                    changes.Add((trip.TripId, trip.Reason, reason));
            }
            return new BranchRepairDelta(recovered, changes);
        }
    }
}
