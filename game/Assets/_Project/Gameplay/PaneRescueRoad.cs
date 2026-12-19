using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescueRoad
    {
        public readonly struct Segment
        {
            public readonly long LengthMm;
            public readonly int Roughness;

            public Segment(long lengthMm, int roughness)
            {
                LengthMm = lengthMm;
                Roughness = roughness;
            }
        }

        public readonly struct Route
        {
            public readonly string Id;
            public readonly long TravelMinutes;
            public readonly IReadOnlyList<Segment> Segments;

            public Route(string id, long travelMinutes, IReadOnlyList<Segment> segments)
            {
                Id = id;
                TravelMinutes = travelMinutes;
                Segments = segments;
            }
        }

        public enum Outcome { CargoBlocked, InvalidData, NoRoute, Selected }

        // All routes leave at the same absolute simulation minute. Roughness and
        // threshold use the same non-negative scenario scale.
        public static (CargoFit.Verdict Fit, Outcome Status,
            (string Id, long RoughMm, long ArrivalMinute, long ExtraMinutes)? Choice)
            Select(CargoFit.Feature? declared, long departureMinute, long deadlineMinute,
                int threshold, IReadOnlyList<Route> routes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);

            if (departureMinute < 0 || deadlineMinute < departureMinute || threshold < 0 || routes == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestRough = 0, bestArrival = 0, fastest = long.MaxValue;
            foreach (var route in routes)
            {
                if (string.IsNullOrWhiteSpace(route.Id) || route.Id != route.Id.Trim() ||
                    !ids.Add(route.Id) || route.TravelMinutes <= 0 ||
                    route.TravelMinutes > long.MaxValue - departureMinute ||
                    route.Segments == null || route.Segments.Count == 0)
                    return (fit, Outcome.InvalidData, null);

                // Validate the entire definition, including late routes and smooth segments.
                long total = 0, rough = 0;
                foreach (var segment in route.Segments)
                {
                    if (segment.LengthMm <= 0 || segment.Roughness < 0 ||
                        segment.LengthMm > long.MaxValue - total)
                        return (fit, Outcome.InvalidData, null);

                    total += segment.LengthMm;
                    if (segment.Roughness > threshold)
                        rough += segment.LengthMm;
                }

                long arrival = departureMinute + route.TravelMinutes;
                if (arrival > deadlineMinute)
                    continue;

                fastest = Math.Min(fastest, arrival);
                if (bestId == null || rough < bestRough ||
                    (rough == bestRough && (arrival < bestArrival ||
                     (arrival == bestArrival && string.CompareOrdinal(route.Id, bestId) < 0))))
                {
                    bestId = route.Id;
                    bestRough = rough;
                    bestArrival = arrival;
                }
            }

            if (bestId == null)
                return (fit, Outcome.NoRoute, null);

            return (fit, Outcome.Selected, (bestId, bestRough, bestArrival, bestArrival - fastest));
        }
    }
}
