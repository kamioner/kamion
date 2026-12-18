using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FossilTourDoors
    {
        public enum Outcome { InvalidData, NoRoute, Selected }

        public readonly struct Route
        {
            public readonly string Id;
            public readonly int LengthMm;
            public readonly IReadOnlyList<string> DoorIds;

            public Route(string id, int lengthMm, params string[] doorIds)
            {
                Id = id;
                LengthMm = lengthMm;
                DoorIds = doorIds;
            }
        }

        public sealed class Result
        {
            public readonly Outcome Status;
            public readonly string RouteId;
            public readonly IReadOnlyList<(string RouteId, string DoorId)> Blocked;

            internal Result(Outcome status, string routeId,
                IReadOnlyList<(string, string)> blocked)
            {
                Status = status;
                RouteId = routeId;
                Blocked = blocked;
            }
        }

        // Total allowances apply once per axis. The crate stays upright and facing forward.
        public static (CargoFit.Verdict Fit, Result Operation) Choose(
            CargoFit.Feature? declared, int widthMm, int heightMm,
            int widthAllowanceMm, int heightAllowanceMm,
            IReadOnlyList<(string Id, int WidthMm, int HeightMm)> doors,
            IReadOnlyList<Route> routes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);

            (CargoFit.Verdict, Result) Invalid() =>
                (fit, new Result(Outcome.InvalidData, null, Array.Empty<(string, string)>()));

            if (doors == null || routes == null || widthMm <= 0 || heightMm <= 0 ||
                widthAllowanceMm < 0 || heightAllowanceMm < 0 ||
                widthMm > int.MaxValue - widthAllowanceMm ||
                heightMm > int.MaxValue - heightAllowanceMm)
                return Invalid();

            int requiredWidth = widthMm + widthAllowanceMm;
            int requiredHeight = heightMm + heightAllowanceMm;
            var passes = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var door in doors)
            {
                if (string.IsNullOrWhiteSpace(door.Id) || door.WidthMm <= 0 ||
                    door.HeightMm <= 0 || passes.ContainsKey(door.Id))
                    return Invalid();

                passes.Add(door.Id, door.WidthMm >= requiredWidth && door.HeightMm >= requiredHeight);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var blocked = new List<(string, string)>();
            Route best = default;
            foreach (var route in routes)
            {
                if (string.IsNullOrWhiteSpace(route.Id) || !seen.Add(route.Id) ||
                    route.LengthMm <= 0 || route.DoorIds == null || route.DoorIds.Count == 0)
                    return Invalid();

                string first = null;
                foreach (string id in route.DoorIds)
                {
                    if (string.IsNullOrWhiteSpace(id) || !passes.TryGetValue(id, out bool fits))
                        return Invalid();
                    if (!fits && first == null) first = id;
                }

                if (first != null)
                    blocked.Add((route.Id, first));
                else if (best.Id == null || route.LengthMm < best.LengthMm ||
                         (route.LengthMm == best.LengthMm && string.CompareOrdinal(route.Id, best.Id) < 0))
                    best = route;
            }

            var status = best.Id == null ? Outcome.NoRoute : Outcome.Selected;
            return (fit, new Result(status, best.Id, blocked.AsReadOnly()));
        }
    }
}
