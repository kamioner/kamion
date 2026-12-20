using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GritDetour
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoRoute, Planned }

        public readonly struct Segment
        {
            public readonly long Meters, Minutes, LimitKg;

            public Segment(long meters, long minutes, long limitKg)
            {
                Meters = meters;
                Minutes = minutes;
                LimitKg = limitKg;
            }
        }

        public readonly struct Route
        {
            public readonly string Id;
            public readonly IReadOnlyList<Segment> Segments;

            public Route(string id, IReadOnlyList<Segment> segments)
            {
                Id = id;
                Segments = segments;
            }
        }

        // All times use the same simulation epoch. No waiting at the gate.
        public static (Outcome Status, string RouteId, long? Meters, long? EtaMinute) Plan(
            CargoFit.Feature? declared, long grossKg, long departureMinute,
            long openMinute, long closeMinute, IReadOnlyList<Route> routes,
            long serviceMinutes = 0)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null, null);

            (Outcome, string, long?, long?) invalid = (Outcome.InvalidInput, null, null, null);
            if (grossKg <= 0 || departureMinute < 0 || openMinute < 0 ||
                closeMinute <= openMinute || serviceMinutes < 0 || routes == null)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestMeters = 0, bestEta = 0;
            foreach (var route in routes)
            {
                if (string.IsNullOrWhiteSpace(route.Id) || route.Id != route.Id.Trim() ||
                    !ids.Add(route.Id) || route.Segments == null || route.Segments.Count == 0)
                    return invalid;

                long meters = 0, eta = departureMinute;
                bool allowed = true;
                foreach (var segment in route.Segments)
                {
                    // Validate even after a weight restriction rules out the route.
                    if (segment.LimitKg < 0 || segment.Meters < 0 || segment.Minutes < 0 ||
                        segment.Meters > long.MaxValue - meters ||
                        segment.Minutes > long.MaxValue - eta)
                        return invalid;

                    allowed &= segment.LimitKg >= grossKg;
                    meters += segment.Meters;
                    eta += segment.Minutes;
                }

                if (serviceMinutes > long.MaxValue - eta)
                    return invalid;
                if (!allowed || eta < openMinute || eta >= closeMinute ||
                    eta + serviceMinutes > closeMinute)
                    continue;

                if (bestId == null || meters < bestMeters ||
                    (meters == bestMeters && (eta < bestEta ||
                     (eta == bestEta && string.CompareOrdinal(route.Id, bestId) < 0))))
                {
                    bestId = route.Id;
                    bestMeters = meters;
                    bestEta = eta;
                }
            }

            if (bestId == null)
                return (Outcome.NoRoute, null, null, null);
            return (Outcome.Planned, bestId, bestMeters, bestEta);
        }
    }
}
