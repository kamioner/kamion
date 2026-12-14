using System;

namespace Game.World.Streaming
{
    /// <summary>Finite lookahead from an accepted LapCursor visit. Each leg runs
    /// from the entry of route[i] to the entry of route[i + 1], in road metres.</summary>
    public sealed class RouteHorizon
    {
        readonly string[] route;
        readonly double[] legs;

        public RouteHorizon(string[] route, double[] legMeters)
        {
            if (route == null) throw new ArgumentNullException(nameof(route));
            if (legMeters == null) throw new ArgumentNullException(nameof(legMeters));
            if (legMeters.Length != route.Length - 1)
                throw new ArgumentException("Expected one length per transition.", nameof(legMeters));
            foreach (string id in route)
                if (string.IsNullOrWhiteSpace(id))
                    throw new ArgumentException("Missing tile ID.", nameof(route));
            foreach (double length in legMeters)
                if (!ValidMeters(length))
                    throw new ArgumentOutOfRangeException(nameof(legMeters));

            this.route = (string[])route.Clone();
            legs = (double[])legMeters.Clone();
        }

        static bool ValidMeters(double meters) => meters >= 0 && meters <= double.MaxValue;

        public readonly struct Entry
        {
            public readonly string TileId;
            public readonly int VisitIndex;
            public readonly double DistanceMeters;

            internal Entry(string id, int index, double distance)
            {
                TileId = id;
                VisitIndex = index;
                DistanceMeters = distance;
            }
        }

        /// <summary>Writes future entries in plan order, including the limit.
        /// Distance starts at the current visit's entry. Returns the number written.</summary>
        public int Scan(int visitIndex, double limitMeters, Span<Entry> destination)
        {
            if (visitIndex < 0 || visitIndex >= route.Length)
                throw new ArgumentOutOfRangeException(nameof(visitIndex));
            if (!ValidMeters(limitMeters))
                throw new ArgumentOutOfRangeException(nameof(limitMeters));

            double distance = 0;
            int count = 0;
            for (int i = visitIndex; i < legs.Length && count < destination.Length; i++)
            {
                distance += legs[i];
                if (distance > limitMeters) break;
                destination[count++] = new Entry(route[i + 1], i + 1, distance);
            }
            return count;
        }
    }
}
