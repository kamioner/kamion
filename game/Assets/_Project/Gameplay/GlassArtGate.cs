using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlassArtGate
    {
        public enum Outcome { InvalidData, Blocked, Selected }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public Outcome? Status { get; }
            public string RouteId { get; }
            public IReadOnlyList<(string RouteId, string PassageId)> Obstacles { get; }

            internal Result(CargoFit.Verdict verdict, Outcome? status = null, string routeId = null,
                IReadOnlyList<(string, string)> obstacles = null)
            {
                Verdict = verdict;
                Status = status;
                RouteId = routeId;
                Obstacles = obstacles;
            }
        }

        // Passage IDs refer to a shared catalogue. A route lists them in traversal order.
        public static Result Choose(CargoFit.Feature? declared, int widthMm, int heightMm,
            int sideClearanceMm, int topClearanceMm,
            IReadOnlyList<(string Id, int WidthMm, int HeightMm)> passages,
            IReadOnlyList<(string Id, int LengthMm, IReadOnlyList<string> PassageIds)> routes)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict);

            Result Invalid() => new Result(verdict, Outcome.InvalidData);
            if (widthMm <= 0 || heightMm <= 0 || sideClearanceMm < 0 || topClearanceMm < 0 ||
                passages == null || routes == null || routes.Count == 0)
                return Invalid();

            long requiredWidth = widthMm + 2L * sideClearanceMm;
            long requiredHeight = (long)heightMm + topClearanceMm;
            var fits = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var passage in passages)
            {
                if (string.IsNullOrWhiteSpace(passage.Id) || passage.WidthMm <= 0 ||
                    passage.HeightMm <= 0 || fits.ContainsKey(passage.Id))
                    return Invalid();

                fits.Add(passage.Id, passage.WidthMm >= requiredWidth && passage.HeightMm >= requiredHeight);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var obstacles = new List<(string, string)>();
            string bestId = null;
            int bestLength = 0;
            foreach (var route in routes)
            {
                if (string.IsNullOrWhiteSpace(route.Id) || !seen.Add(route.Id) || route.LengthMm <= 0 ||
                    route.PassageIds == null || route.PassageIds.Count == 0)
                    return Invalid();

                string first = null;
                foreach (string id in route.PassageIds)
                {
                    // Validate references even beyond the first obstruction.
                    if (id == null || !fits.TryGetValue(id, out bool passable))
                        return Invalid();
                    if (!passable && first == null)
                        first = id;
                }

                if (first != null)
                    obstacles.Add((route.Id, first));
                else if (bestId == null || route.LengthMm < bestLength ||
                    (route.LengthMm == bestLength && string.CompareOrdinal(route.Id, bestId) < 0))
                {
                    bestId = route.Id;
                    bestLength = route.LengthMm;
                }
            }

            return new Result(verdict, bestId == null ? Outcome.Blocked : Outcome.Selected,
                bestId, obstacles.AsReadOnly());
        }
    }
}
