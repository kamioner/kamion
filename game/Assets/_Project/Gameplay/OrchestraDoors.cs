using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraDoors
    {
        public readonly struct Door
        {
            public readonly string Id;
            public readonly int WidthMm, HeightMm;

            public Door(string id, int widthMm, int heightMm)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }
        }

        public sealed class Route
        {
            public readonly string Id;
            public readonly int Metres;
            public readonly IReadOnlyList<string> DoorIds;

            public Route(string id, int metres, IReadOnlyList<string> doorIds)
            {
                Id = id;
                Metres = metres;
                DoorIds = doorIds;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, NoRoute, Planned }

        public sealed class Plan
        {
            public readonly string RouteId;
            public readonly int Metres;
            public readonly bool QuarterTurn;
            public readonly IReadOnlyList<string> DoorIds;

            internal Plan(Route route, bool quarterTurn)
            {
                RouteId = route.Id;
                Metres = route.Metres;
                QuarterTurn = quarterTurn;
                DoorIds = new List<string>(route.DoorIds).AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Verdict, Outcome Status, Plan Plan) Choose(
            CargoFit.Feature? declared, int widthMm, int depthMm, int heightMm,
            int sideClearanceMm, bool canTurn, IReadOnlyList<Door> doors, IReadOnlyList<Route> routes)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.NotEvaluated, null);

            var invalid = (verdict, Outcome.InvalidData, (Plan)null);
            if (widthMm <= 0 || depthMm <= 0 || heightMm <= 0 || sideClearanceMm < 0 ||
                doors == null || routes == null)
                return invalid;

            var byId = new Dictionary<string, Door>(StringComparer.Ordinal);
            foreach (var door in doors)
            {
                if (string.IsNullOrWhiteSpace(door.Id) || door.WidthMm <= 0 || door.HeightMm <= 0 ||
                    !byId.TryAdd(door.Id, door))
                    return invalid;
            }

            long straightMm = widthMm + 2L * sideClearanceMm;
            long turnedMm = depthMm + 2L * sideClearanceMm;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Route best = null;
            bool turn = false;
            foreach (var route in routes)
            {
                if (route == null || string.IsNullOrWhiteSpace(route.Id) || !ids.Add(route.Id) ||
                    route.Metres <= 0 || route.DoorIds == null || route.DoorIds.Count == 0)
                    return invalid;

                // Keep validating references even after a blocked doorway.
                bool straight = true, turned = canTurn;
                foreach (string id in route.DoorIds)
                {
                    if (id == null || !byId.TryGetValue(id, out var door))
                        return invalid;
                    straight &= door.HeightMm >= heightMm && door.WidthMm >= straightMm;
                    turned &= door.HeightMm >= heightMm && door.WidthMm >= turnedMm;
                }

                if (!straight && !turned) continue;
                if (best == null || route.Metres < best.Metres ||
                    (route.Metres == best.Metres && string.CompareOrdinal(route.Id, best.Id) < 0))
                {
                    best = route;
                    turn = !straight;
                }
            }

            if (best == null) return (verdict, Outcome.NoRoute, null);
            return (verdict, Outcome.Planned, new Plan(best, turn));
        }
    }
}
