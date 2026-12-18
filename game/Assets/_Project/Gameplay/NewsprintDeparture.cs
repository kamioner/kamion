using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NewsprintDeparture
    {
        public enum Decision { Unknown, Incompatible, InvalidData, Infeasible, Feasible }

        // A visit has a unique ID. Several visits may serve the same point.
        public readonly struct Visit
        {
            public readonly string Id, PointId;
            public readonly long DriveMinutes, ServiceMinutes, FinishByMinute;

            public Visit(string id, string pointId, long driveMinutes, long serviceMinutes, long finishByMinute)
            {
                Id = id;
                PointId = pointId;
                DriveMinutes = driveMinutes;
                ServiceMinutes = serviceMinutes;
                FinishByMinute = finishByMinute;
            }
        }

        public sealed class Result
        {
            public Decision Status { get; }
            public long? LatestStartMinute { get; }
            public IReadOnlyList<string> BindingPointIds { get; }

            internal Result(Decision status, long? latest = null, List<string> points = null)
            {
                Status = status;
                LatestStartMinute = latest;
                BindingPointIds = points == null ? Array.Empty<string>() : points.AsReadOnly();
            }
        }

        // Absolute simulation minutes, including after midnight. An infeasible
        // route retains its theoretical bound, even if it precedes minute zero.
        public static Result Plan(CargoFit.Feature? declared, long printReadyMinute, IReadOnlyList<Visit> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit == CargoFit.Verdict.Incompatible ? Decision.Incompatible : Decision.Unknown);

            if (printReadyMinute < 0 || route == null || route.Count == 0)
                return new Result(Decision.InvalidData);

            var visits = new HashSet<string>(StringComparer.Ordinal);
            var binding = new HashSet<string>(StringComparer.Ordinal);
            long elapsed = 0, latest = long.MaxValue;
            foreach (var visit in route)
            {
                if (string.IsNullOrWhiteSpace(visit.Id) || string.IsNullOrWhiteSpace(visit.PointId) ||
                    !visits.Add(visit.Id) || visit.FinishByMinute < 0 ||
                    visit.DriveMinutes < 0 || visit.ServiceMinutes < 0 ||
                    visit.DriveMinutes > long.MaxValue - elapsed ||
                    visit.ServiceMinutes > long.MaxValue - elapsed - visit.DriveMinutes)
                    return new Result(Decision.InvalidData);

                elapsed += visit.DriveMinutes + visit.ServiceMinutes;
                long bound = visit.FinishByMinute - elapsed;
                if (bound < latest)
                {
                    latest = bound;
                    binding.Clear();
                }
                if (bound == latest) binding.Add(visit.PointId);
            }

            var points = new List<string>(binding);
            points.Sort(StringComparer.Ordinal);
            return new Result(latest < printReadyMinute ? Decision.Infeasible : Decision.Feasible, latest, points);
        }
    }
}
