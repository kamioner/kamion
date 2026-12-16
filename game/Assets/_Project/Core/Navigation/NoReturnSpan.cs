namespace Game.Core.Navigation
{
    /// <summary>Full edges without a return path in the graph. The mask describes connectivity,
    /// not a legal U-turn restriction. Both indices refer to RoutePath.Directed and are inclusive.</summary>
    public readonly struct NoReturnSpan
    {
        public readonly int StartIndex;
        public readonly int EndIndex;
        public readonly double LengthMeters;

        private NoReturnSpan(int start, int end, double meters)
        {
            StartIndex = start;
            EndIndex = end;
            LengthMeters = meters;
        }

        /// <summary>Returns the first longest run, or false if no traversed edge is marked.</summary>
        public static bool TryFindLongest(RouteGraph graph, RoutePath path, out NoReturnSpan span)
        {
            span = default;
            bool found = false;
            int start = 0;
            double meters = 0;
            for (int i = 0; i <= path.DirectedCount; i++)
            {
                if (i < path.DirectedCount)
                {
                    int edge = RouteGraph.EdgeOf(path.Directed[i]);
                    if (graph.EdgeNoReturn(edge))
                    {
                        meters += graph.EdgeLength[edge];
                        continue;
                    }
                }

                // An unmarked edge and the end of the path both close the current run.
                if (start < i && (!found || meters > span.LengthMeters))
                {
                    span = new NoReturnSpan(start, i - 1, meters);
                    found = true;
                }
                start = i + 1;
                meters = 0;
            }
            return found;
        }
    }
}
