using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoStops
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, Feasible, Late }

        // All times are absolute simulation minutes except leg and service durations.
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long LegMinutes, OpensAt, ClosesAt, ServiceMinutes;

            public Stop(string id, long legMinutes, long opensAt, long closesAt, long serviceMinutes)
            {
                Id = id;
                LegMinutes = legMinutes;
                OpensAt = opensAt;
                ClosesAt = closesAt;
                ServiceMinutes = serviceMinutes;
            }
        }

        public readonly struct Visit
        {
            public readonly string Id;
            public readonly long Arrival, ServiceStart, Finish;
            public long WaitMinutes => ServiceStart - Arrival;

            internal Visit(Stop stop, long previousFinish)
            {
                Id = stop.Id;
                Arrival = checked(previousFinish + stop.LegMinutes);
                ServiceStart = Math.Max(Arrival, stop.OpensAt);
                Finish = checked(ServiceStart + stop.ServiceMinutes);
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly IReadOnlyList<Visit> Visits;
            public readonly string FirstLateId;
            public readonly long LateMinutes;

            internal Result(Outcome status, IReadOnlyList<Visit> visits = null,
                string firstLateId = null, long lateMinutes = 0)
            {
                Status = status;
                Visits = visits ?? Array.Empty<Visit>();
                FirstLateId = firstLateId;
                LateMinutes = lateMinutes;
            }
        }

        // Each leg starts at the preceding stop, so the input defines route order.
        public static Result Evaluate(long start, IReadOnlyList<Stop> stops, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Outcome.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Outcome.Incompatible);
            if (start < 0 || stops == null || stops.Count == 0) return new Result(Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var visits = new Visit[stops.Count];
            string firstLate = null;
            long delay = 0;
            long time = start;
            for (int i = 0; i < visits.Length; i++)
            {
                Stop stop = stops[i];
                if (string.IsNullOrWhiteSpace(stop.Id) || stop.Id != stop.Id.Trim() || !ids.Add(stop.Id) ||
                    stop.LegMinutes < 0 || stop.OpensAt < 0 || stop.ClosesAt <= stop.OpensAt ||
                    stop.ServiceMinutes <= 0)
                    return new Result(Outcome.InvalidData);

                try
                {
                    visits[i] = new Visit(stop, time);
                }
                catch (OverflowException)
                {
                    return new Result(Outcome.InvalidData);
                }

                time = visits[i].Finish;
                if (firstLate == null && time > stop.ClosesAt)
                {
                    firstLate = stop.Id;
                    delay = time - stop.ClosesAt;
                }
            }

            return new Result(firstLate == null ? Outcome.Feasible : Outcome.Late,
                Array.AsReadOnly(visits), firstLate, delay);
        }
    }
}
