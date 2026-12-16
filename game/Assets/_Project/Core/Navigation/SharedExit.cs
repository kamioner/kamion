using System;

namespace Game.Core.Navigation
{
    public static class SharedExit
    {
        /// <summary>
        /// Both plans must use the same graph. Each exit supplies a manoeuvre index and
        /// a directed outgoing edge. Input order is arbitrary. Prefer the greatest index
        /// in A, then in B. Ignore missing edges and inactive indices. Null means no match.
        /// </summary>
        public static (int Incoming, int Outgoing, int IndexA, int IndexB)? FindLast(
            RoutePath a, ReadOnlySpan<(int Index, int Outgoing)> exitsA,
            RoutePath b, ReadOnlySpan<(int Index, int Outgoing)> exitsB)
        {
            (int Incoming, int Outgoing, int IndexA, int IndexB)? best = null;
            foreach (var x in exitsA)
            {
                if (x.Index < 0 || x.Index >= a.ManCount || x.Outgoing < 0) continue;
                if (best.HasValue && x.Index <= best.Value.IndexA) continue;
                int incoming = a.ManIn[x.Index];
                if (incoming < 0) continue;

                int lastB = -1;
                foreach (var y in exitsB)
                {
                    if (y.Index <= lastB || y.Index >= b.ManCount) continue;
                    if (y.Outgoing == x.Outgoing && b.ManIn[y.Index] == incoming)
                        lastB = y.Index;
                }
                if (lastB >= 0) best = (incoming, x.Outgoing, x.Index, lastB);
            }
            return best;
        }
    }
}
