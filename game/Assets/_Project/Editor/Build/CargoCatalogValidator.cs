using System;
using System.Collections.Generic;
using Game.UI.Navigation;
using Game.Vehicle.Runtime;
using Game.World.Streaming;

namespace Game.Editor.Build
{
    public static class CargoCatalogValidator
    {
        public const string CatalogPath = "Nav/cargo_trips.authored";
        const string Schema = "truck-sim-pl/cargo-trips/1";
        // Same EPSG:2180 seam tolerance as PORTAL_TOL_M in tools/worldgen/streaming/tile_graph.py.
        const double SeamToleranceM = 2.0;

        public static void Validate(NavTripsData catalog, NavTripsData ordinaryTrips, TileGraph graph,
            Action<string> error, Action<string> pending)
        {
            if (catalog?.schema != Schema) error($"catalog.schema: expected {Schema}");
            if (catalog?.trips == null)
            {
                error("catalog.trips: missing array");
                return;
            }

            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var trip in ordinaryTrips.trips ?? Array.Empty<NavTripData>())
                if (!string.IsNullOrEmpty(trip?.id)) ids.Add(trip.id);

            for (int i = 0; i < catalog.trips.Length; i++)
            {
                var trip = catalog.trips[i];
                string entry = $"trips[{i}]";
                if (trip == null)
                {
                    error($"{entry}: expected a trip");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(trip.id) || trip.id != trip.id.Trim())
                    error($"{entry}.id: expected a non-blank ID without surrounding whitespace");
                else if (!ids.Add(trip.id))
                    error($"{entry} ({trip.id}).id: duplicate trip ID (case-insensitive, including ordinary destinations)");

                string context = $"{entry} ({trip.id})";
                void Error(string field, string reason) => error($"{context}.{field}: {reason}");
                void Incomplete(string field, string reason) =>
                    (trip.surveyAccepted ? error : pending)($"{context}.{field}: {reason}");

                // CanStartJob compares the exact enum name to the catalog value.
                if (string.IsNullOrWhiteSpace(trip.cargoPreset))
                    Error("cargoPreset", "required preset name is missing");
                else if (!Enum.IsDefined(typeof(CargoPreset), trip.cargoPreset))
                    Error("cargoPreset", $"unknown preset '{trip.cargoPreset}', expected {string.Join(", ", Enum.GetNames(typeof(CargoPreset)))} (case-sensitive)");

                if (trip.tiles == null || trip.tiles.Length == 0)
                {
                    Error("tiles", "expected at least one tile");
                    continue;
                }

                var tileIndices = new int[trip.tiles.Length];
                for (int j = 0; j < trip.tiles.Length; j++)
                {
                    string id = trip.tiles[j];
                    tileIndices[j] = graph.IndexOf(id);
                    if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                        Error($"tiles[{j}]", "expected a tile ID without surrounding whitespace");
                    else if (tileIndices[j] < 0)
                        Incomplete($"tiles[{j}]", $"'{id}' is absent from the streaming graph");
                }

                int last = trip.tiles.Length - 1;
                if (string.IsNullOrWhiteSpace(trip.goalTile) || trip.goalTile != trip.tiles[last])
                    Error("goalTile", $"expected last tile '{trip.tiles[last]}'");

                int count = trip.joins?.Length ?? 0;
                if (count != last)
                {
                    string reason = $"expected {last} seams, got {count}";
                    if (count == 0) Incomplete("joins", reason);
                    else Error("joins", reason);
                }
                for (int j = 0; j < count; j++)
                    ValidateJoin(trip.joins[j], j, trip.tiles, tileIndices, graph, Error);

                CheckEndpoint("pickup", trip.pickupX, trip.pickupY, tileIndices[0]);
                CheckEndpoint("goal", trip.goalX, trip.goalY, tileIndices[last]);
                if (trip.pickupRadiusM == 0) Incomplete("pickupRadiusM", "missing measured radius");
                else if (!PositiveFinite(trip.pickupRadiusM))
                    Error("pickupRadiusM", "expected a positive finite radius in metres");

                void CheckEndpoint(string field, double x, double y, int tile)
                {
                    if (x == 0 && y == 0)
                        Incomplete($"{field}X/{field}Y", "missing measured EPSG:2180 point");
                    else if (CheckCoordinates(field + "X", field + "Y", x, y, Error) && tile >= 0 &&
                             !graph.Contains(tile, x, y))
                        Error($"{field}X/{field}Y", $"point lies outside tile '{graph.Tiles[tile].id}'");
                }
            }
        }

        static void ValidateJoin(NavTripJoin join, int index, string[] tiles, int[] tileIndices,
            TileGraph graph, Action<string, string> error)
        {
            string field = $"joins[{index}]";
            if (join == null)
            {
                error(field, "expected a seam");
                return;
            }

            bool matches = index + 1 < tiles.Length;
            if (matches)
            {
                if (join.from != tiles[index])
                {
                    error($"{field}.from", $"expected '{tiles[index]}', got '{join.from}'");
                    matches = false;
                }
                if (join.to != tiles[index + 1])
                {
                    error($"{field}.to", $"expected '{tiles[index + 1]}', got '{join.to}'");
                    matches = false;
                }
            }

            TileSide side = TileGraph.ParseSide(join.side);
            bool cardinal = IsCardinal(side);
            if (!cardinal) error($"{field}.side", $"expected N, E, S or W, got '{join.side}'");
            bool coordinates = CheckCoordinates($"{field}.x", $"{field}.y", join.x, join.y, error);
            if (!matches) return;

            int from = tileIndices[index], to = tileIndices[index + 1];
            if (from < 0 || to < 0) return; // A draft may reference tiles absent from the current graph.
            TileSide shared = graph.SideOf(from, to);
            if (!IsCardinal(shared))
                error($"{field}.from/to", $"'{join.from}' and '{join.to}' do not share a tile edge");
            else
            {
                if (cardinal && shared != side)
                    error($"{field}.side", $"expected '{shared}' on the edge from '{join.from}' to '{join.to}'");
                if (coordinates && (!graph.Contains(from, join.x, join.y, SeamToleranceM) ||
                                    !graph.Contains(to, join.x, join.y, SeamToleranceM)))
                    error($"{field}.x/y", $"point lies outside the shared edge of '{join.from}' and '{join.to}' (2 m tolerance)");
            }
        }

        static bool CheckCoordinates(string fieldX, string fieldY, double x, double y, Action<string, string> error)
        {
            bool validX = PositiveFinite(x), validY = PositiveFinite(y);
            const string reason = "expected a positive finite EPSG:2180 coordinate";
            if (!validX) error(fieldX, reason);
            if (!validY) error(fieldY, reason);
            return validX && validY;
        }

        static bool PositiveFinite(double value) => value > 0 && !double.IsInfinity(value);

        static bool IsCardinal(TileSide side) =>
            side == TileSide.N || side == TileSide.E || side == TileSide.S || side == TileSide.W;
    }
}
