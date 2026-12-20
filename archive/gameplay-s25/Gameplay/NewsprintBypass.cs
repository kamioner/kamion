using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NewsprintBypass
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Planned }

        public readonly struct Point
        {
            public readonly string Id;
            public readonly long ServiceMinutes;

            public Point(string id, long serviceMinutes)
            {
                Id = id;
                ServiceMinutes = serviceMinutes;
            }
        }

        // Multiple consignments can share a single service completion time.
        public readonly struct Delivery
        {
            public readonly string PointId;
            public readonly long Copies, DeadlineMinute;

            public Delivery(string pointId, long copies, long deadlineMinute)
            {
                PointId = pointId;
                Copies = copies;
                DeadlineMinute = deadlineMinute;
            }
        }

        public readonly struct Route
        {
            public readonly string Id;
            public readonly IReadOnlyList<(string PointId, long DriveMinutes)> Stops;

            public Route(string id, params (string PointId, long DriveMinutes)[] stops)
            {
                Id = id;
                Stops = stops;
            }
        }

        public readonly struct Score
        {
            public readonly string RouteId;
            public readonly long OnTimeCopies, DurationMinutes;

            internal Score(string id, long copies, long duration)
            {
                RouteId = id;
                OnTimeCopies = copies;
                DurationMinutes = duration;
            }

            internal bool Beats(Score other)
            {
                if (OnTimeCopies != other.OnTimeCopies) return OnTimeCopies > other.OnTimeCopies;
                if (DurationMinutes != other.DurationMinutes) return DurationMinutes < other.DurationMinutes;
                return string.CompareOrdinal(RouteId, other.RouteId) < 0;
            }
        }

        public readonly struct Result
        {
            public readonly Status Decision;
            public readonly Score? Baseline, Best;

            internal Result(Status decision, Score? baseline = null, Score? best = null)
            {
                Decision = decision;
                Baseline = baseline;
                Best = best;
            }
        }

        public static Result Choose(CargoFit.Feature? declared, long startMinute, string closedId,
            IReadOnlyList<Point> points, IReadOnlyList<Delivery> deliveries,
            Route baseline, IReadOnlyList<Route> variants)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            var invalid = new Result(Status.InvalidData);
            if (startMinute < 0 || string.IsNullOrWhiteSpace(closedId) ||
                points == null || deliveries == null || variants == null) return invalid;

            var services = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var point in points)
            {
                if (string.IsNullOrWhiteSpace(point.Id) || point.ServiceMinutes < 0 ||
                    !services.TryAdd(point.Id, point.ServiceMinutes)) return invalid;
            }
            if (!services.ContainsKey(closedId)) return invalid;

            var orders = new Dictionary<string, List<Delivery>>(StringComparer.Ordinal);
            foreach (var order in deliveries)
            {
                if (order.PointId == null || !services.ContainsKey(order.PointId) ||
                    order.Copies <= 0 || order.DeadlineMinute < 0) return invalid;
                if (!orders.TryGetValue(order.PointId, out var group))
                    orders.Add(order.PointId, group = new List<Delivery>());
                group.Add(order);
            }

            var routeIds = new HashSet<string>(StringComparer.Ordinal);
            bool TryScore(Route route, out Score? score)
            {
                score = null;
                if (string.IsNullOrWhiteSpace(route.Id) || !routeIds.Add(route.Id) ||
                    route.Stops == null) return false;

                var seen = new HashSet<string>(StringComparer.Ordinal);
                long minute = startMinute, copies = 0;
                bool hasOpenStop = false;
                foreach (var (id, drive) in route.Stops)
                {
                    if (id == null || !services.TryGetValue(id, out long service) ||
                        drive < 0 || !seen.Add(id)) return false;
                    minute = checked(minute + drive);
                    // A listed closed stop still costs the inbound drive, but no service.
                    if (id == closedId) continue;
                    hasOpenStop = true;
                    minute = checked(minute + service);
                    if (!orders.TryGetValue(id, out var group)) continue;
                    foreach (var order in group)
                        if (minute <= order.DeadlineMinute)
                            copies = checked(copies + order.Copies);
                }
                if (hasOpenStop) score = new Score(route.Id, copies, minute - startMinute);
                return true;
            }

            try
            {
                if (!TryScore(baseline, out var original)) return invalid;
                var best = original;
                foreach (var route in variants)
                {
                    if (!TryScore(route, out var candidate)) return invalid;
                    if (candidate.HasValue && (!best.HasValue || candidate.Value.Beats(best.Value)))
                        best = candidate;
                }
                return new Result(best.HasValue ? Status.Planned : Status.Infeasible, original, best);
            }
            catch (OverflowException)
            {
                return invalid;
            }
        }
    }
}
