using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class YardGateChange
    {
        /// <summary>Zero-based indices of arrivals at another gate of the same yard. Missing points break adjacency.</summary>
        public static IReadOnlyList<int> Indices(IReadOnlyList<GateWaypoint> route)
        {
            if (route == null) throw new ArgumentNullException(nameof(route));

            var changes = new List<int>();
            for (int i = 1; i < route.Count; i++)
            {
                var previous = route[i - 1];
                var current = route[i];
                if (previous != null && current != null &&
                    previous.RegionId == current.RegionId &&
                    previous.CompanyId == current.CompanyId &&
                    previous.GateId != current.GateId)
                    changes.Add(i);
            }
            return changes;
        }
    }
}
