using System.Collections.Generic;
using Game.UI.Navigation;
using Game.World.Streaming;
using UnityEngine;

namespace Game.Gameplay.Traffic
{
    /// <summary>
    /// Finds the carriageway of a delivery with the game's own route planner (packed graphs, turn restrictions, seams).
    /// One tile per <see cref="Step"/>, so the work is spread over frames after the start. Used once, then dropped.
    /// </summary>
    public sealed class RoadTrafficPlan
    {
        readonly NavTrip m_Trip;
        readonly Vector2 m_Start;
        readonly float m_Heading;
        int m_Next;

        public string Problem { get; private set; } = "";
        public bool Ok => Problem.Length == 0 && m_Trip != null && m_Next >= m_Trip.Legs.Length;

        // Callers outside the navigation assembly can plan a single route straight from the packed catalog.
        public static RoadTrafficPlan FromJson(string catalog, string tripId, TileGraph tiles) =>
            new RoadTrafficPlan(JsonUtility.FromJson<NavTripsData>(catalog)?.Find(tripId), tiles);

        public RoadTrafficPlan(NavTripData trip, TileGraph tiles)
        {
            if (trip == null || tiles == null) { Problem = "no such trip"; return; }
            m_Trip = new NavTrip(trip, id =>
            {
                int i = tiles.IndexOf(id);
                return i < 0 ? (false, 0, 0) : (true, tiles.Tiles[i].anchorX, tiles.Tiles[i].anchorY);
            });
            if (m_Trip.Failed || m_Trip.Legs.Length == 0) { Problem = m_Trip.FailReason; return; }
            m_Start = new Vector2((float)(trip.startX - m_Trip.Legs[0].AnchorX), (float)(trip.startY - m_Trip.Legs[0].AnchorY));
            m_Heading = trip.startYawDeg;
        }

        /// <summary>Plans the next tile. True when finished (see <see cref="Ok"/>).</summary>
        public bool Step()
        {
            if (Problem.Length > 0 || m_Next >= m_Trip.Legs.Length) return true;
            if (!m_Trip.PlanLeg(m_Next, m_Start, m_Heading))
            {
                Problem = m_Trip.Legs[m_Next].RegionId + ": " + m_Trip.Legs[m_Next].Status;
                return true;
            }
            return ++m_Next >= m_Trip.Legs.Length;
        }

        public void Build(RoadTrafficConfig config, RoadTrafficConfig.Route route, List<RoadTrafficSection> output)
        {
            if (Ok) RoadTrafficSection.Build(route.trip, Pieces(), config, route.lastM, route.firstM, output);
        }

        /// <summary>The whole route as one line, junctions included (offline drive tests).</summary>
        public RoadTrafficSection WholeRoute(RoadTrafficConfig config) => Ok ? RoadTrafficSection.Whole(m_Trip.Id, Pieces(), config) : null;

        RoadTrafficSection.Piece[] Pieces()
        {
            var pieces = new RoadTrafficSection.Piece[m_Trip.Legs.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                var leg = m_Trip.Legs[i];
                pieces[i] = new RoadTrafficSection.Piece(leg.Graph, leg.Path.Directed, leg.Path.DirectedCount, leg.AnchorX, leg.AnchorY);
            }
            return pieces;
        }
    }
}
