using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class WindowRackGate
    {
        public enum Outcome { NotEvaluated, InvalidData, NoPassableRoute, Planned }
        public enum Obstacle { Unknown, TooNarrow, TooLow, TooNarrowAndLow }

        // Null denotes a missing measurement. Clearance IDs are local to a route.
        public readonly struct Clearance
        {
            public readonly string Id;
            public readonly int? WidthMm, HeightMm;

            public Clearance(string id, int? widthMm, int? heightMm)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }
        }

        public readonly struct Route
        {
            public readonly string Id;
            public readonly int Metres;
            public readonly IReadOnlyList<Clearance> Clearances;

            public Route(string id, int metres, params Clearance[] clearances)
            {
                Id = id;
                Metres = metres;
                Clearances = clearances;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public int? ShortestMetres { get; }
            // First ID is the selected entrance. Remaining IDs are equally short.
            public IReadOnlyList<string> ShortestIds { get; }
            public IReadOnlyList<(string RouteId, string ClearanceId, Obstacle Reason)> Rejected { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, int? metres = null,
                List<string> ids = null, List<(string, string, Obstacle)> rejected = null)
            {
                Fit = fit;
                Status = status;
                ShortestMetres = metres;
                ShortestIds = ids?.AsReadOnly() ?? (IReadOnlyList<string>)Array.Empty<string>();
                Rejected = rejected?.AsReadOnly() ??
                    (IReadOnlyList<(string, string, Obstacle)>)Array.Empty<(string, string, Obstacle)>();
            }
        }

        public static Result Evaluate(CargoFit.Feature? declared, int loadedWidthMm, int loadedHeightMm,
            int sideMarginMm, int roofMarginMm, IReadOnlyList<Route> routes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            long width = loadedWidthMm + 2L * sideMarginMm;
            long height = (long)loadedHeightMm + roofMarginMm;
            if (loadedWidthMm <= 0 || loadedHeightMm <= 0 || sideMarginMm < 0 || roofMarginMm < 0 ||
                width > int.MaxValue || height > int.MaxValue || routes == null)
                return new Result(fit, Outcome.InvalidData);

            var routeIds = new HashSet<string>(StringComparer.Ordinal);
            var clearanceIds = new HashSet<string>(StringComparer.Ordinal);
            var shortest = new List<string>();
            var rejected = new List<(string, string, Obstacle)>();
            int? best = null;
            foreach (var route in routes)
            {
                if (string.IsNullOrWhiteSpace(route.Id) || !routeIds.Add(route.Id) ||
                    route.Metres <= 0 || route.Clearances == null)
                    return new Result(fit, Outcome.InvalidData);

                clearanceIds.Clear();
                bool blocked = false;
                foreach (var gate in route.Clearances)
                {
                    if (string.IsNullOrWhiteSpace(gate.Id) || !clearanceIds.Add(gate.Id) ||
                        gate.WidthMm <= 0 || gate.HeightMm <= 0)
                        return new Result(fit, Outcome.InvalidData);

                    // Keep validating later definitions even after the first obstacle.
                    if (blocked) continue;
                    bool narrow = gate.WidthMm < width;
                    bool low = gate.HeightMm < height;
                    Obstacle reason;
                    if (!gate.WidthMm.HasValue || !gate.HeightMm.HasValue) reason = Obstacle.Unknown;
                    else if (narrow && low) reason = Obstacle.TooNarrowAndLow;
                    else if (narrow) reason = Obstacle.TooNarrow;
                    else if (low) reason = Obstacle.TooLow;
                    else continue;

                    rejected.Add((route.Id, gate.Id, reason));
                    blocked = true;
                }

                if (blocked) continue;
                if (!best.HasValue || route.Metres < best)
                {
                    best = route.Metres;
                    shortest.Clear();
                }
                if (route.Metres == best) shortest.Add(route.Id);
            }

            shortest.Sort(StringComparer.Ordinal);
            return new Result(fit, best.HasValue ? Outcome.Planned : Outcome.NoPassableRoute,
                best, shortest, rejected);
        }
    }
}
