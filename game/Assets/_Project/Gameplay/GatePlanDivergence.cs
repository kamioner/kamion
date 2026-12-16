using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public readonly struct GatePlanDivergence
    {
        public enum Change { Identical, Extended, Shortened, Diverged }

        public int CommonPrefixLength { get; }
        // Null means that this plan ends at the common prefix.
        public GateWaypoint FirstBefore { get; }
        public GateWaypoint FirstAfter { get; }
        public Change Kind => FirstBefore == null
            ? (FirstAfter == null ? Change.Identical : Change.Extended)
            : (FirstAfter == null ? Change.Shortened : Change.Diverged);

        GatePlanDivergence(int length, GateWaypoint before, GateWaypoint after)
        {
            CommonPrefixLength = length;
            FirstBefore = before;
            FirstAfter = after;
        }

        public static GatePlanDivergence Compare(IReadOnlyList<GateWaypoint> before,
            IReadOnlyList<GateWaypoint> after)
        {
            Validate(before, nameof(before));
            Validate(after, nameof(after));

            int length = Math.Min(before.Count, after.Count);
            for (int i = 0; i < length; i++)
            {
                var a = before[i];
                var b = after[i];
                if (!string.Equals(a.RegionId, b.RegionId, StringComparison.Ordinal) ||
                    !string.Equals(a.CompanyId, b.CompanyId, StringComparison.Ordinal) ||
                    !string.Equals(a.GateId, b.GateId, StringComparison.Ordinal))
                    return new GatePlanDivergence(i, a, b);
            }

            return new GatePlanDivergence(length,
                length < before.Count ? before[length] : null,
                length < after.Count ? after[length] : null);
        }

        // Validate even the suffix beyond the first difference.
        static void Validate(IReadOnlyList<GateWaypoint> plan, string name)
        {
            if (plan == null) throw new ArgumentNullException(name);
            for (int i = 0; i < plan.Count; i++)
                if (plan[i] == null) throw new ArgumentException($"Missing waypoint at index {i}.", name);
        }
    }
}
