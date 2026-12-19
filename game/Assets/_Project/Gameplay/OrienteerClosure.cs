using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrienteerClosure
    {
        public readonly struct Route
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> PointIds;
            public readonly long? ConfirmedMinute;

            public Route(string id, IReadOnlyList<string> pointIds, long? confirmedMinute)
            {
                Id = id;
                PointIds = pointIds;
                ConfirmedMinute = confirmedMinute;
            }
        }

        public enum Status { InvalidData, Blocked, Ready }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? LatestConfirmation;
            public readonly long? PickupMinute;
            public readonly IReadOnlyList<string> BlockingRoutes;

            internal Result(Status state, long? latest = null, long? pickup = null,
                IReadOnlyList<string> blockers = null)
            {
                State = state;
                LatestConfirmation = latest;
                PickupMinute = pickup;
                BlockingRoutes = blockers ?? Array.Empty<string>();
            }
        }

        // Each route supplies its complete point membership and one optional confirmation.
        public static (CargoFit.Verdict Fit, Result? Operation) Evaluate(
            CargoFit.Feature? declared, string pointId, long dismantlingMinutes,
            IReadOnlyList<Route> routes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);

            var invalid = new Result(Status.InvalidData);
            if (string.IsNullOrWhiteSpace(pointId) || dismantlingMinutes < 0 || routes == null)
                return (fit, invalid);

            var routeIds = new HashSet<string>(StringComparer.Ordinal);
            var points = new HashSet<string>(StringComparer.Ordinal);
            var blockers = new List<string>();
            long? latest = null;
            foreach (var route in routes)
            {
                if (string.IsNullOrWhiteSpace(route.Id) || !routeIds.Add(route.Id) ||
                    route.ConfirmedMinute < 0 || route.PointIds == null || route.PointIds.Count == 0)
                    return (fit, invalid);

                points.Clear();
                foreach (string id in route.PointIds)
                    if (string.IsNullOrWhiteSpace(id) || !points.Add(id))
                        return (fit, invalid);

                if (!points.Contains(pointId)) continue;
                if (!route.ConfirmedMinute.HasValue)
                    blockers.Add(route.Id);
                else if (!latest.HasValue || route.ConfirmedMinute > latest)
                    latest = route.ConfirmedMinute;
            }

            if (latest > long.MaxValue - dismantlingMinutes) return (fit, invalid);
            if (blockers.Count != 0)
            {
                blockers.Sort(StringComparer.Ordinal);
                return (fit, new Result(Status.Blocked, latest, blockers: blockers.AsReadOnly()));
            }

            if (!latest.HasValue) return (fit, invalid);
            return (fit, new Result(Status.Ready, latest, latest + dismantlingMinutes));
        }
    }
}
