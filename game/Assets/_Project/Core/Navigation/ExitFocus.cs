namespace Game.Core.Navigation
{
    /// <summary>Selection shared by route-plan skins. Capture before the planner reuses its path buffer.</summary>
    public sealed class ExitFocus
    {
        RouteGraph graph;
        int incoming;
        Maneuver type;
        byte exit;
        int occurrence;

        bool Matches(RoutePath path, int i) =>
            path.ManIn[i] == incoming && path.ManType[i] == type && path.ManExit[i] == exit;

        public void Clear() => graph = null;

        public bool TryCapture(RouteGraph source, RoutePath path, int index)
        {
            Clear();
            if (source == null || path == null || index < 0 || index >= path.ManCount ||
                path.ManIn[index] < 0 || (uint)path.ManPoint[index] >= (uint)path.Count)
                return false;

            graph = source;
            incoming = path.ManIn[index];
            type = path.ManType[index];
            exit = path.ManExit[index];
            occurrence = 0;
            for (int i = 0; i < index; i++)
                if (Matches(path, i)) occurrence++;
            return true;
        }

        /// <summary>Returns the current manoeuvre and ManPoint indices. Losing the selection is permanent.</summary>
        public bool TryRestore(RouteGraph current, RoutePath path, out int index, out int point)
        {
            if (graph != null && ReferenceEquals(graph, current) && path != null)
            {
                int remaining = occurrence;
                for (int i = 0; i < path.ManCount; i++)
                {
                    if (!Matches(path, i)) continue;
                    if (remaining-- > 0) continue;
                    if ((uint)path.ManPoint[i] >= (uint)path.Count) break;
                    index = i;
                    point = path.ManPoint[i];
                    return true;
                }
            }

            Clear();
            index = point = -1;
            return false;
        }
    }
}
