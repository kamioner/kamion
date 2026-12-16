using System;

namespace Game.World.Streaming
{
    /// <summary>
    /// Tracks an ordered itinerary independently of TileGraph's physical tile indices.
    /// Input is a stream of tile entries, so adjacent identical IDs are ambiguous.
    /// </summary>
    public sealed class LapCursor
    {
        readonly string[] visits;

        public LapCursor(string[] route)
        {
            if (route == null) throw new ArgumentNullException(nameof(route));
            visits = (string[])route.Clone();
            for (int i = 0; i < visits.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(visits[i]))
                    throw new ArgumentException("Missing tile ID.", nameof(route));
                if (i > 0 && visits[i] == visits[i - 1])
                    throw new ArgumentException("Consecutive visits require distinct tile IDs.", nameof(route));
            }
        }

        /// <summary>Zero-based visit, or -1 before the first accepted entry.</summary>
        public int VisitIndex { get; private set; } = -1;
        public int FinalVisitIndex => visits.Length - 1;
        public string NextTileId => VisitIndex + 1 < visits.Length ? visits[VisitIndex + 1] : null;

        /// <summary>Only the expected entry advances. Replays and out-of-order signals leave progress intact.</summary>
        public bool TryEnter(string tileId)
        {
            if (tileId == null || tileId != NextTileId) return false;
            VisitIndex++;
            return true;
        }
    }
}
