using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardAlleyTurn
    {
        public enum Condition { Width, TurnRadius }

        public sealed class Result
        {
            // Null selection means every supplied route failed a contractual limit.
            public (string Id, long LengthMm)? Selected { get; }
            public IReadOnlyList<(string RouteId, string SegmentId, Condition Failed)> Rejections { get; }

            internal Result((string, long)? selected, List<(string, string, Condition)> rejections)
            {
                Selected = selected;
                Rejections = rejections.AsReadOnly();
            }
        }

        // Invalid definitions throw ArgumentException. A blocked cargo declaration skips validation.
        public static (CargoFit.Verdict Status, Result Outcome) Choose(
            CargoFit.Feature? declared, int minWidthMm, int minRadiusMm,
            IReadOnlyList<(string Id, long LengthMm, int WidthMm, int RadiusMm)> segments,
            IReadOnlyList<(string Id, string[] SegmentIds)> routes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (minWidthMm <= 0) throw new ArgumentOutOfRangeException(nameof(minWidthMm));
            if (minRadiusMm <= 0) throw new ArgumentOutOfRangeException(nameof(minRadiusMm));
            if (segments == null || segments.Count == 0)
                throw new ArgumentException("Expected segment definitions.", nameof(segments));
            if (routes == null || routes.Count == 0)
                throw new ArgumentException("Expected at least one route.", nameof(routes));

            var byId = new Dictionary<string, (long LengthMm, int WidthMm, int RadiusMm)>(StringComparer.Ordinal);
            foreach (var s in segments)
            {
                if (string.IsNullOrWhiteSpace(s.Id) || s.LengthMm <= 0 || s.WidthMm <= 0 || s.RadiusMm <= 0)
                    throw new ArgumentException("Invalid segment.", nameof(segments));
                byId.Add(s.Id, (s.LengthMm, s.WidthMm, s.RadiusMm));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var rejected = new List<(string, string, Condition)>();
            (string Id, long LengthMm)? best = null;
            foreach (var route in routes)
            {
                if (string.IsNullOrWhiteSpace(route.Id) || !seen.Add(route.Id) ||
                    route.SegmentIds == null || route.SegmentIds.Length == 0)
                    throw new ArgumentException("Invalid or duplicate route.", nameof(routes));

                long length = 0;
                bool blocked = false;
                foreach (string id in route.SegmentIds)
                {
                    if (id == null || !byId.TryGetValue(id, out var s))
                        throw new ArgumentException("Unknown segment ID.", nameof(routes));
                    if (s.LengthMm > long.MaxValue - length)
                        throw new ArgumentException("Route length exceeds Int64.", nameof(routes));
                    length += s.LengthMm;

                    // Validate the entire sequence, but report only the first failure, width first.
                    if (blocked || (s.WidthMm >= minWidthMm && s.RadiusMm >= minRadiusMm)) continue;
                    rejected.Add((route.Id, id, s.WidthMm < minWidthMm ? Condition.Width : Condition.TurnRadius));
                    blocked = true;
                }

                if (blocked) continue;
                if (!best.HasValue || length < best.Value.LengthMm ||
                    (length == best.Value.LengthMm && string.CompareOrdinal(route.Id, best.Value.Id) < 0))
                    best = (route.Id, length);
            }
            return (fit.Status, new Result(best, rejected));
        }
    }
}
