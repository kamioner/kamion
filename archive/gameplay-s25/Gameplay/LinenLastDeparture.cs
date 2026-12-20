using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LinenLastDeparture
    {
        // Minutes from simulation start. Service starts at or after opening.
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly int Opens, Closes, Service;

            public Stop(string id, int opens, int closes, int service)
            {
                Id = id;
                Opens = opens;
                Closes = closes;
                Service = service;
            }
        }

        // Each visit includes travel from the laundry or the preceding visit.
        public readonly struct Visit
        {
            public readonly string StopId;
            public readonly int Travel;

            public Visit(string stopId, int travel)
            {
                StopId = stopId;
                Travel = travel;
            }
        }

        public enum Outcome { CargoBlocked, InvalidData, Impossible, Feasible }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly int? LatestDeparture;
            public readonly int? Slack;
            public readonly string LimitingId;

            internal Result(CargoFit.Verdict fit, Outcome status, int? departure = null,
                int? slack = null, string limitingId = null)
            {
                Fit = fit;
                Status = status;
                LatestDeparture = departure;
                Slack = slack;
                LimitingId = limitingId;
            }
        }

        public static Result Calculate(CargoFit.Feature? declared, int ready,
            IReadOnlyList<Stop> stops, IReadOnlyList<Visit> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.CargoBlocked);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (ready < 0 || stops == null || route == null || route.Count == 0)
                return invalid;

            var byId = new Dictionary<string, Stop>(StringComparer.Ordinal);
            foreach (var stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || stop.Opens < 0 ||
                    stop.Closes < stop.Opens || stop.Service < 0 || byId.ContainsKey(stop.Id))
                    return invalid;
                byId.Add(stop.Id, stop);
            }
            foreach (var visit in route)
                if (visit.Travel < 0 || string.IsNullOrWhiteSpace(visit.StopId) ||
                    !byId.ContainsKey(visit.StopId))
                    return invalid;

            // Work backwards. An earlier arrival can wait, but a later opening
            // cannot be repaired by departing the laundry earlier.
            long deadline = long.MaxValue;
            string limiting = null;
            for (int i = route.Count - 1; i >= 0; --i)
            {
                var visit = route[i];
                var stop = byId[visit.StopId];
                if (stop.Closes < deadline ||
                    (stop.Closes == deadline && string.CompareOrdinal(stop.Id, limiting) < 0))
                {
                    deadline = stop.Closes;
                    limiting = stop.Id;
                }

                long latestStart = deadline - stop.Service;
                if (latestStart < stop.Opens || latestStart < visit.Travel)
                    return new Result(fit, Outcome.Impossible);
                deadline = latestStart - visit.Travel;
            }

            // Bounded by [0, first closing]. Preserve negative slack for a late batch.
            int departure = checked((int)deadline);
            return new Result(fit, departure < ready ? Outcome.Impossible : Outcome.Feasible,
                departure, departure - ready, limiting);
        }
    }
}
