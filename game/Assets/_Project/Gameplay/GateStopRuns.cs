using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GateStopRuns
    {
        public readonly struct Run
        {
            public int StartIndex { get; }
            public int Count { get; }
            public GateWaypoint Waypoint { get; }
            public bool IsResolved => Waypoint != null;

            internal Run(int startIndex, int count, GateWaypoint waypoint)
            {
                StartIndex = startIndex;
                Count = count;
                Waypoint = waypoint;
            }
        }

        /// <summary>One TryCreate output per delivery, in plan order.
        /// Each null occupies its own unresolved run. Indices are zero-based.</summary>
        public static IReadOnlyList<Run> Build(IReadOnlyList<GateWaypoint> plan)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));

            var runs = new List<Run>();
            int start = 0;
            while (start < plan.Count)
            {
                var first = plan[start];
                int end = start + 1;
                if (first != null)
                    while (end < plan.Count && SameGate(first, plan[end]))
                        end++;

                runs.Add(new Run(start, end - start, first));
                start = end;
            }
            return runs.AsReadOnly();
        }

        static bool SameGate(GateWaypoint first, GateWaypoint next) =>
            next != null &&
            string.Equals(first.RegionId, next.RegionId, StringComparison.Ordinal) &&
            string.Equals(first.CompanyId, next.CompanyId, StringComparison.Ordinal) &&
            string.Equals(first.GateId, next.GateId, StringComparison.Ordinal);
    }
}
