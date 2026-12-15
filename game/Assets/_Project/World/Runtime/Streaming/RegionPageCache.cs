using System;
using System.Collections.Generic;

namespace Game.World.Streaming
{
    // Both pages store the same canonical portal. The source supplies a stable ID
    // because tile-graph/1 has no portal ID field.
    public readonly struct RegionPortal
    {
        public readonly string Id, From, To;
        public readonly TileSide Side;
        public readonly double X, Y;

        public RegionPortal(string id, PortalData data)
        {
            Id = id;
            From = data.from;
            To = data.to;
            Side = TileGraph.ParseSide(data.side);
            X = data.x;
            Y = data.y;
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(From) || string.IsNullOrEmpty(To)
                || From == To || Side == TileSide.None)
                throw new ArgumentException("Invalid portal");
        }

        public bool Matches(RegionPortal other) =>
            Id == other.Id && From == other.From && To == other.To &&
            Side == other.Side && X == other.X && Y == other.Y;
    }

    public sealed class RegionPage
    {
        public readonly string Id;
        internal readonly RegionPortal[] Portals;

        public RegionPage(string id, params RegionPortal[] portals)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException(nameof(id));
            Id = id;
            Portals = (RegionPortal[])portals.Clone();
            foreach (var portal in Portals)
                if (portal.From != id && portal.To != id)
                    throw new ArgumentException("Unrelated portal", nameof(portals));
        }
    }

    public enum RegionStep { MissingPage, EndOfRoad, BrokenPortal, Connected }

    /// <summary>Metadata only. Read returns null for an unavailable page. No negative caching.</summary>
    public sealed class RegionPageCache
    {
        readonly Func<string, RegionPage> read;
        readonly int capacity;
        readonly LinkedList<RegionPage> lru = new LinkedList<RegionPage>();
        readonly Dictionary<string, LinkedListNode<RegionPage>> pages =
            new Dictionary<string, LinkedListNode<RegionPage>>();

        public int Count => pages.Count;
        public int Peak { get; private set; }
        public int Evictions { get; private set; }
        public int Loads { get; private set; }

        public RegionPageCache(int capacity, Func<string, RegionPage> read)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            this.capacity = capacity;
            this.read = read ?? throw new ArgumentNullException(nameof(read));
        }

        RegionPage Get(string id)
        {
            if (pages.TryGetValue(id, out var node))
            {
                lru.Remove(node);
                lru.AddFirst(node);
                return node.Value;
            }

            var page = read(id);
            if (page == null || page.Id != id) return null;
            if (Count == capacity)
            {
                pages.Remove(lru.Last.Value.Id);
                lru.RemoveLast();
                Evictions++;
            }
            pages.Add(id, lru.AddFirst(page));
            Loads++;
            Peak = Math.Max(Peak, Count);
            return page;
        }

        // Enumerate exits on a side by ordinal. Never expose a destination before
        // verifying the reciprocal entry, even when loading it evicts the source.
        public RegionStep Step(string current, TileSide side, out string next,
            out RegionPortal crossing, int ordinal = 0)
        {
            if (ordinal < 0) throw new ArgumentOutOfRangeException(nameof(ordinal));
            next = null;
            crossing = default;
            var page = Get(current);
            if (page == null) return RegionStep.MissingPage;
            foreach (var portal in page.Portals)
            {
                bool forward = portal.From == current;
                if ((forward ? portal.Side : TileGraph.Opposite(portal.Side)) != side) continue;
                if (ordinal-- > 0) continue;
                string target = forward ? portal.To : portal.From;
                var neighbor = Get(target);
                if (neighbor == null) return RegionStep.MissingPage;
                foreach (var other in neighbor.Portals)
                {
                    if (!portal.Matches(other)) continue;
                    next = target;
                    crossing = portal;
                    return RegionStep.Connected;
                }
                return RegionStep.BrokenPortal;
            }
            return RegionStep.EndOfRoad;
        }
    }
}
