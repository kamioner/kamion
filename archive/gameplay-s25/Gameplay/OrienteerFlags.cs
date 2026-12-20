using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrienteerFlags
    {
        public enum Outcome { InvalidData, InsufficientStock, Ready }

        public sealed class Plan
        {
            public int Points { get; }
            public int Reserve { get; }
            public int Total => Points + Reserve;
            public IReadOnlyList<(string SectorId, int Points, int Reserve)> BySector { get; }

            internal Plan(int points, int reserve,
                List<(string, int, int)> rows)
            {
                Points = points;
                Reserve = reserve;
                BySector = rows.AsReadOnly();
            }
        }

        // Physical point IDs are global. Stock is optional for demand-only queries.
        public static (CargoFit.Verdict Verdict, Outcome? Status, Plan Result) Count(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, int Reserve)> sectors,
            IReadOnlyList<(string Id, string SectorId)> points,
            IReadOnlyList<(string Id, IReadOnlyList<string> Visits)> routes,
            int? stock = null)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);

            var invalid = (verdict, (Outcome?)Outcome.InvalidData, (Plan)null);
            if (sectors == null || points == null || routes == null || routes.Count == 0 || stock < 0)
                return invalid;

            var reserves = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var sector in sectors)
            {
                if (!ValidId(sector.Id) || sector.Reserve < 0 ||
                    !reserves.TryAdd(sector.Id, sector.Reserve))
                    return invalid;
            }

            var locations = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var point in points)
            {
                if (!ValidId(point.Id) || point.SectorId == null ||
                    !reserves.ContainsKey(point.SectorId) || !locations.TryAdd(point.Id, point.SectorId))
                    return invalid;
            }

            var routeIds = new HashSet<string>(StringComparer.Ordinal);
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var route in routes)
            {
                if (!ValidId(route.Id) || !routeIds.Add(route.Id) ||
                    route.Visits == null || route.Visits.Count == 0)
                    return invalid;

                foreach (var id in route.Visits)
                {
                    if (id == null || !locations.TryGetValue(id, out var sector))
                        return invalid;
                    if (!visited.Add(id)) continue;
                    counts.TryGetValue(sector, out int count);
                    counts[sector] = count + 1;
                }
            }

            var rows = new List<(string, int, int)>(counts.Count);
            long reserve = 0;
            foreach (var entry in counts)
            {
                int spare = reserves[entry.Key];
                reserve += spare;
                rows.Add((entry.Key, entry.Value, spare));
            }

            if (reserve + visited.Count > int.MaxValue) return invalid;
            var plan = new Plan(visited.Count, (int)reserve, rows);
            return (verdict, stock < plan.Total ? Outcome.InsufficientStock : Outcome.Ready, plan);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
