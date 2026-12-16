using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GateReturnLookup
    {
        public enum Status { InvalidPlan, InvalidIndex, Gap, EndOfPlan, Found }

        /// <summary>
        /// Search strictly after startIndex. A missing waypoint at the start or before
        /// the first match makes the return uncertain. Only Found carries visit details.
        /// </summary>
        public static (Status State, int? Index, int? StopsBetween, bool? GateChanged, string GateId)
            FindNext(IReadOnlyList<GateWaypoint> plan, int startIndex)
        {
            if (plan == null)
                return (Status.InvalidPlan, null, null, null, null);
            if (startIndex < 0 || startIndex >= plan.Count)
                return (Status.InvalidIndex, null, null, null, null);

            var start = plan[startIndex];
            if (start == null)
                return (Status.Gap, null, null, null, null);

            for (int i = startIndex + 1; i < plan.Count; i++)
            {
                var visit = plan[i];
                if (visit == null)
                    return (Status.Gap, null, null, null, null);
                if (!string.Equals(start.RegionId, visit.RegionId, StringComparison.Ordinal) ||
                    !string.Equals(start.CompanyId, visit.CompanyId, StringComparison.Ordinal))
                    continue;

                bool changed = !string.Equals(start.GateId, visit.GateId, StringComparison.Ordinal);
                return (Status.Found, i, i - startIndex - 1, changed, visit.GateId);
            }

            return (Status.EndOfPlan, null, null, null, null);
        }
    }
}
