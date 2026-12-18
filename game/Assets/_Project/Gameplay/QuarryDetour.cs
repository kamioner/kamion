using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryDetour
    {
        public enum Limit { Unknown, Unlimited, Restricted }
        public enum Status { InvalidInput, Unknown, Incompatible, MissingLimit, NoRoute, Found }

        public readonly struct Segment
        {
            public readonly long Meters;
            public readonly Limit Restriction;
            public readonly long? MaxGrossKg;

            public Segment(long meters, Limit restriction, long? maxGrossKg = null)
            {
                Meters = meters;
                Restriction = restriction;
                MaxGrossKg = maxGrossKg;
            }
        }

        public readonly struct Route
        {
            public readonly string Id;
            public readonly IReadOnlyList<Segment> Segments;

            public Route(string id, params Segment[] segments)
            {
                Id = id;
                Segments = segments;
            }
        }

        public static (Status Outcome, string RouteId, long Meters) Find(
            CargoFit.Feature? declared, long grossKg, IReadOnlyList<Route> routes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null, 0);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Incompatible, null, 0);
            if (grossKg <= 0 || routes == null) return (Status.InvalidInput, null, 0);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestMeters = 0;
            bool missingLimit = false;
            foreach (var route in routes)
            {
                if (string.IsNullOrWhiteSpace(route.Id) || !ids.Add(route.Id) ||
                    route.Segments == null || route.Segments.Count == 0)
                    return (Status.InvalidInput, null, 0);

                long meters = 0;
                bool blocked = false, unknown = false;
                foreach (var segment in route.Segments)
                {
                    if (segment.Meters <= 0 || segment.Meters > long.MaxValue - meters)
                        return (Status.InvalidInput, null, 0);
                    meters += segment.Meters;

                    switch (segment.Restriction)
                    {
                        case Limit.Unknown when segment.MaxGrossKg == null:
                            unknown = true;
                            break;
                        case Limit.Unlimited when segment.MaxGrossKg == null:
                            break;
                        case Limit.Restricted when segment.MaxGrossKg > 0:
                            blocked |= grossKg > segment.MaxGrossKg.Value;
                            break;
                        default:
                            return (Status.InvalidInput, null, 0);
                    }
                }

                // A known obstruction rules out the route even if another limit is missing.
                if (blocked) continue;
                if (unknown)
                {
                    missingLimit = true;
                    continue;
                }
                if (bestId == null || meters < bestMeters ||
                    (meters == bestMeters && string.CompareOrdinal(route.Id, bestId) < 0))
                {
                    bestId = route.Id;
                    bestMeters = meters;
                }
            }

            if (bestId != null) return (Status.Found, bestId, bestMeters);
            return (missingLimit ? Status.MissingLimit : Status.NoRoute, null, 0);
        }
    }
}
