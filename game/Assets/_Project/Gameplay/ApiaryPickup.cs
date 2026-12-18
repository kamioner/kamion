using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiaryPickup
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, Feasible, Late }

        // All times are simulation minutes. Travel is measured from the preceding stop or depot.
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long Travel, Open, Close, Service;

            public Stop(string id, long travel, long open, long close, long service)
            {
                Id = id;
                Travel = travel;
                Open = open;
                Close = close;
                Service = service;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly IReadOnlyList<long> Starts;
            public readonly string FirstLateId;
            public readonly long LateMinutes;

            internal Result(Outcome status, long[] starts = null, string firstLateId = null, long lateMinutes = 0)
            {
                Status = status;
                Starts = Array.AsReadOnly(starts ?? Array.Empty<long>());
                FirstLateId = firstLateId;
                LateMinutes = lateMinutes;
            }
        }

        // Starts follow the fixed route, including the projected visits after the first missed window.
        public static Result Plan(CargoFit.Feature? declared, long start, IReadOnlyList<Stop> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Outcome.Incompatible : Outcome.Unknown);

            if (start < 0 || route == null || route.Count == 0)
                return new Result(Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var starts = new long[route.Count];
            string firstLate = null;
            long delay = 0;
            long departure = start;
            for (int i = 0; i < starts.Length; i++)
            {
                Stop stop = route[i];
                if (string.IsNullOrWhiteSpace(stop.Id) || !ids.Add(stop.Id) ||
                    stop.Open < 0 || stop.Close < stop.Open || stop.Service < 0 ||
                    stop.Travel < 0 || stop.Travel > long.MaxValue - departure)
                    return new Result(Outcome.InvalidData);

                starts[i] = Math.Max(departure + stop.Travel, stop.Open);
                if (stop.Service > long.MaxValue - starts[i])
                    return new Result(Outcome.InvalidData);

                departure = starts[i] + stop.Service;
                if (firstLate == null && departure > stop.Close)
                {
                    firstLate = stop.Id;
                    delay = departure - stop.Close;
                }
            }

            return new Result(firstLate == null ? Outcome.Feasible : Outcome.Late, starts, firstLate, delay);
        }
    }
}
