using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStageDetour
    {
        public enum Outcome { CargoRejected, InvalidData, Infeasible, Planned }

        public sealed class Segment
        {
            public string Id;
            public long Minutes;
            public long FeeGrosz;
            public IReadOnlyList<(long From, long To)> Closures = Array.Empty<(long, long)>();
        }

        public sealed class Route
        {
            public string Id;
            public IReadOnlyList<string> SegmentIds;
        }

        public readonly struct Plan
        {
            public readonly string RouteId;
            public readonly long ArrivalMinute;
            public readonly long CostGrosz;

            internal Plan(string id, long arrival, long cost)
            {
                RouteId = id;
                ArrivalMinute = arrival;
                CostGrosz = cost;
            }

            internal bool Beats(Plan other)
            {
                if (ArrivalMinute != other.ArrivalMinute) return ArrivalMinute < other.ArrivalMinute;
                if (CostGrosz != other.CostGrosz) return CostGrosz < other.CostGrosz;
                return string.CompareOrdinal(RouteId, other.RouteId) < 0;
            }
        }

        public static (CargoFit.Verdict Cargo, Outcome Status, Plan? Choice) Select(
            CargoFit.Feature? declared, long departureMinute,
            IReadOnlyList<Segment> segments, IReadOnlyList<Route> routes)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (cargo != CargoFit.Verdict.Compatible)
                return (cargo, Outcome.CargoRejected, null);

            var invalid = (cargo, Outcome.InvalidData, (Plan?)null);
            if (departureMinute < 0 || segments == null || routes == null) return invalid;

            var byId = new Dictionary<string, Segment>(StringComparer.Ordinal);
            foreach (var segment in segments)
            {
                if (segment == null || string.IsNullOrWhiteSpace(segment.Id) ||
                    segment.Minutes <= 0 || segment.FeeGrosz < 0 || segment.Closures == null ||
                    byId.ContainsKey(segment.Id)) return invalid;
                foreach (var window in segment.Closures)
                    if (window.From < 0 || window.To <= window.From) return invalid;
                byId.Add(segment.Id, segment);
            }

            Plan? best = null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var route in routes)
            {
                if (route == null || string.IsNullOrWhiteSpace(route.Id) || !ids.Add(route.Id) ||
                    route.SegmentIds == null || route.SegmentIds.Count == 0) return invalid;

                long minute = departureMinute;
                long cost = 0;
                bool blocked = false;
                foreach (var id in route.SegmentIds)
                {
                    if (id == null || !byId.TryGetValue(id, out var segment)) return invalid;
                    // Continue validating the remaining references even after a blocked entry.
                    foreach (var window in segment.Closures)
                        if (window.From <= minute && minute < window.To) blocked = true;

                    if (minute > long.MaxValue - segment.Minutes ||
                        cost > long.MaxValue - segment.FeeGrosz) return invalid;
                    minute += segment.Minutes;
                    cost += segment.FeeGrosz;
                }

                var candidate = new Plan(route.Id, minute, cost);
                if (!blocked && (!best.HasValue || candidate.Beats(best.Value))) best = candidate;
            }
            return (cargo, best.HasValue ? Outcome.Planned : Outcome.Infeasible, best);
        }
    }
}
