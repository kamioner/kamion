using System;
using Game.Core.Navigation;

namespace Game.Gameplay.Traffic
{
    // One instance per session agent. TrafficTick keeps cumulative distance across tiles.
    public sealed class TrafficPortal
    {
        public readonly struct Endpoint
        {
            public readonly RouteGraph Tile;
            public readonly TrafficConnector.Port Port;
            public readonly long Key;
            // Orientation along the shared road, independent of each tile's edge ordering.
            public readonly bool Forward;
            public readonly Func<bool> Ready;

            public Endpoint(RouteGraph tile, TrafficConnector.Port port, long key, bool forward, Func<bool> ready)
            {
                Tile = tile;
                Port = port;
                Key = key;
                Forward = forward;
                Ready = ready;
            }

            internal double Length => Tile.GeomLength(Port.Directed >> 1);

            internal bool Boundary(bool exit, out int lanes)
            {
                lanes = 0;
                int d = Port.Directed;
                if (Tile == null || !Port.Level.HasValue || d < 0 || d >= Tile.DirectedCount)
                    return false;
                int node = exit ? Tile.EndNode(d) : Tile.StartNode(d);
                if ((Tile.NodeFlags[node] & RouteGraph.FlagNodeBoundary) == 0 ||
                    !(Length > 0) || double.IsInfinity(Length) ||
                    !TrafficLane.TrySample(Tile, d, Port.Lane, exit ? (float)Length : 0,
                        Port.Section, out var sample)) return false;
                lanes = sample.Count;
                return true;
            }
        }

        public Endpoint Current { get; private set; }
        public Endpoint? Tail { get; private set; }
        public TrafficTick.Agent Local { get; private set; }
        public double TailMetres => Tail.HasValue ? rearOffset - Local.S : 0;
        readonly double rearOffset;
        double entry, lastS;

        // rearOffset is measured from the agent's reference point to the rear of the set.
        public TrafficPortal(Endpoint start, TrafficTick.Agent agent, double rearOffset)
        {
            if (!(rearOffset > 0) || double.IsInfinity(rearOffset))
                throw new ArgumentOutOfRangeException(nameof(rearOffset));
            if (!(agent.S >= 0) || double.IsInfinity(agent.S))
                throw new ArgumentOutOfRangeException(nameof(agent));
            if (start.Tile == null || start.Port.Directed < 0 || start.Port.Directed >= start.Tile.DirectedCount)
                throw new ArgumentException(nameof(start));
            Current = start;
            Local = agent;
            lastS = agent.S;
            this.rearOffset = rearOffset;
        }

        // Publish the local position even on ordinary steps. Supply all candidate entries,
        // including unloaded neighbours, so readiness cannot resolve an ambiguous pair.
        public bool Step(TrafficTick.Agent agent, ReadOnlySpan<Endpoint> entries)
        {
            if (agent.Id != Local.Id || !(agent.S >= lastS) || double.IsInfinity(agent.S))
                throw new ArgumentException(nameof(agent));

            lastS = agent.S;
            double s = agent.S - entry;
            if (s >= rearOffset) Tail = null;
            bool crossed = false;
            if (!Tail.HasValue && s >= Current.Length && Current.Ready?.Invoke() == true && TryPair(entries, out var next))
            {
                entry += Current.Length;
                s = agent.S - entry;
                if (s < rearOffset) Tail = Current;
                Current = next;
                crossed = true;
            }
            Local = new TrafficTick.Agent(agent.Id, s, agent.Speed);
            return crossed;
        }

        bool TryPair(ReadOnlySpan<Endpoint> entries, out Endpoint next)
        {
            next = default;
            if (!Current.Boundary(true, out int lanes)) return false;
            foreach (var candidate in entries)
            {
                if (candidate.Tile == Current.Tile || candidate.Key != Current.Key ||
                    candidate.Forward != Current.Forward || candidate.Port.Level != Current.Port.Level ||
                    candidate.Port.Lane != Current.Port.Lane ||
                    !candidate.Boundary(false, out int count) || count != lanes) continue;
                if (next.Tile != null) return false;
                next = candidate;
            }
            return next.Ready?.Invoke() == true;
        }
    }
}

