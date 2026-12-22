using System;

namespace Game.World.Streaming
{
    /// <summary>Import/streaming rules for a single road closure. Heights are region-local absolute elevations.</summary>
    public static class EdgeClosureRules
    {
        /// <summary>Authored region metadata exported to the tile graph; missing metadata defaults to standalone.</summary>
        public static bool NeedsNeighbourContext(TileGraph graph, string region)
        {
            int i = graph != null ? graph.IndexOf(region) : -1;
            return i >= 0 && graph.Tiles[i].needsNeighbourContext;
        }

        /// <summary>
        /// Static capture context (visual-qa, world-edge-s24): the edge neighbours of <paramref name="tile"/> on the sides
        /// where the tile closes at least one road (<paramref name="closedSides"/>). In the game those seams open as soon as
        /// both tiles are Ready (the neighbour is Ready ~380 m before the seam on PC), so a single-tile render that keeps
        /// them closed shows a barrier the driver never sees. Sides without a graph neighbour (outer edge of the world)
        /// stay closed. Order: N, E, S, W, then the camera-radius neighbours in graph order.
        /// Second rule (the same as <see cref="StreamingPolicy"/>): any graph neighbour (edge or corner) whose rectangle is
        /// within <paramref name="loadRadiusM"/> of a camera position (absolute EPSG:2180 east / north) is loaded too - the
        /// game would have it resident with the vehicle there, so its seams with the ring-1 tiles are open as well (a spawn
        /// near a tile corner otherwise still shows the closure of the corner seam far down the road).
        /// </summary>
        public static string[] QaNeighbourIds(TileGraph graph, int tile, TileSide closedSides,
            double[] camE = null, double[] camN = null, double loadRadiusM = 0.0)
        {
            if (graph == null || tile < 0 || tile >= graph.Count) return System.Array.Empty<string>();
            var ids = new System.Collections.Generic.List<string>(8);
            foreach (var side in k_EdgeSides)
            {
                if ((closedSides & side) == 0) continue;
                int j = graph.NeighborOn(tile, side);
                if (j >= 0) ids.Add(graph.Tiles[j].id);
            }
            int cams = camE != null && camN != null ? System.Math.Min(camE.Length, camN.Length) : 0;
            foreach (int j in graph.Neighbors[tile])
            {
                if (ids.Contains(graph.Tiles[j].id)) continue;
                for (int c = 0; c < cams; c++)
                    if (graph.DistanceTo(j, camE[c], camN[c]) <= loadRadiusM) { ids.Add(graph.Tiles[j].id); break; }
            }
            return ids.ToArray();
        }

        static readonly TileSide[] k_EdgeSides = { TileSide.N, TileSide.E, TileSide.S, TileSide.W };

        public static bool StreamingRequested(string argument, string region, bool desktop, bool? enabledOverride, TileGraph graph = null) =>
            enabledOverride ?? (argument == "1" ||
                (string.IsNullOrEmpty(argument) && desktop && NeedsNeighbourContext(graph, region)));

        public static bool IsOpen(TileSide side, TileSide openSides) =>
            side != TileSide.None && (openSides & side) == side;

        // Called once per closure at collection. A road name is not an identifier. Use the
        // portal of the actual tile pair, in the owner's local frame (independent of rebases).
        // -1 means outer edge, missing connection data or ambiguous match. Never guess nearest.
        public static int ConnectedNeighbour(TileGraph graph, int tile, int row, TileSide[] sides, float[] east, float[] north, RouteCorridorData[] corridors = null)
        {
            var owner = graph.Tiles[tile];
            var side = sides[row];
            int rows = 0, neighbours = 0, single = -1, match = -1;
            foreach (var s in sides) if (s == side) rows++;
            for (int k = 0; k < graph.Neighbors[tile].Length; k++)
            {
                if (graph.NeighborSides[tile][k] != side) continue;
                single = graph.Neighbors[tile][k];
                neighbours++;
            }
            if (neighbours == 0) return -1;
            // Legacy single exit: route portals do not enumerate all ordinary roads.
            if (rows == 1 && neighbours == 1) return single;

            // WORKING_VALUE: default setback along the road (ADR 0169) + portal gap (ADR 0235).
            const double reachM = 60.0 + 2.0;
            bool ambiguous = false;
            // The primary graph allows one outgoing route. Branches are exported as corridor joins.
            foreach (var p in graph.Portals)
                Consider(p.from, p.to, p.side, p.x, p.y);
            if (corridors != null)
                foreach (var corridor in corridors)
                    if (corridor.joins != null)
                        foreach (var join in corridor.joins)
                            Consider(join.from, join.to, join.side, join.x, join.y);
            return ambiguous ? -1 : match;

            void Consider(string from, string to, string edge, double x, double y)
            {
                bool forward = from == owner.id;
                if (!forward && to != owner.id) return;
                var direction = TileGraph.ParseSide(edge);
                if ((forward ? direction : TileGraph.Opposite(direction)) != side) return;
                int other = graph.IndexOf(forward ? to : from);
                int k = Array.IndexOf(graph.Neighbors[tile], other);
                if (k < 0 || graph.NeighborSides[tile][k] != side) return;

                int candidate = -1;
                for (int i = 0; i < sides.Length; i++)
                {
                    if (sides[i] != side) continue;
                    double dx = x - owner.anchorX - east[i], dy = y - owner.anchorY - north[i];
                    if (!(dx * dx + dy * dy <= reachM * reachM)) continue;
                    if (candidate >= 0) { candidate = -1; break; }
                    candidate = i;
                }
                if (candidate != row) return;
                if (match >= 0 && match != other) ambiguous = true;
                match = other;
            }
        }

        // Secondary roads have no route portal. Require one exact graph cut on
        // each side; old scenes and ambiguous continuations remain closed.
        public static bool PairedCut(WorldBoundary.Closure[] local, int row, WorldBoundary.Closure[] remote,
            WorldBoundary.Closure[] localCuts = null)
        {
            if (local == null || row < 0 || row >= local.Length || remote == null) return false;
            var cut = local[row];
            if (string.IsNullOrEmpty(cut.seamKey) || cut.exitSide == TileSide.None) return false;
            for (int i = 0; i < local.Length; i++)
                if (i != row && local[i].seamKey == cut.seamKey) return false;
            if (localCuts != null)
            {
                int count = 0;
                foreach (var entry in localCuts)
                    if (entry.seamKey == cut.seamKey && entry.exitSide == cut.exitSide) count++;
                if (count != 1) return false;
            }
            int matches = 0;
            foreach (var other in remote)
                if (other.seamKey == cut.seamKey && other.exitSide == TileGraph.Opposite(cut.exitSide)) matches++;
            return matches == 1;
        }

        public static bool SeamReady(TileState owner, TileState neighbour, bool neighbourPresent, bool leaving) =>
            owner == TileState.Ready && neighbour == TileState.Ready && neighbourPresent && !leaving;

        /// <summary>
        /// Road collision is exported as asphalt even for concrete roads (roads/meshing.py).
        /// col_concrete also contains building roofs: it must never be a road-height source.
        /// Terrain is a fallback; a cooked road above it wins (including bridge decks).
        /// </summary>
        public static int HeightPriority(string colliderName, bool belongsToRegion, float normalY)
        {
            if (!belongsToRegion || normalY < 0.5f) return 0;
            switch (colliderName)
            {
                case "col_asphalt": case "col_yard_asphalt": case "col_paving_stones": case "col_sett": case "col_gravel": return 2;
                case "col_terrain": return 1;
                default: return 0;
            }
        }

        /// <summary>Order-independent hit reduction; never substitutes a roof, obstacle or another tile.</summary>
        public static void ConsiderHeight(int priority, float localY, ref int bestPriority, ref float bestY)
        {
            if (priority <= 0 || float.IsNaN(localY) || float.IsInfinity(localY)) return;
            if (priority > bestPriority || (priority == bestPriority && localY > bestY))
            { bestPriority = priority; bestY = localY; }
        }
    }
}
