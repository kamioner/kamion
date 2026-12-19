using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapLoad
    {
        public enum Outcome { Blocked, InvalidData, OverLimit, Feasible }
        public enum Phase { Start, AfterUnload, AfterReturns }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> Unload;
            public readonly IReadOnlyList<(string Id, long Grams)> Returns;

            public Stop(string id, IReadOnlyList<string> unload,
                IReadOnlyList<(string Id, long Grams)> returns)
            {
                Id = id;
                Unload = unload;
                Returns = returns;
            }
        }

        public readonly struct Reading
        {
            public readonly string StopId; // null only at departure
            public readonly Phase Stage;
            public readonly long Grams;

            internal Reading(string stopId, Phase stage, long grams)
            {
                StopId = stopId;
                Stage = stage;
                Grams = grams;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public IReadOnlyList<Reading> Readings { get; }
            public Reading? FirstExcess { get; }
            public long? MaximumGrams { get; }

            internal Result(CargoFit.Verdict fit, Outcome status,
                List<Reading> readings = null, Reading? first = null, long? maximum = null)
            {
                Fit = fit;
                Status = status;
                Readings = readings == null ? Array.Empty<Reading>() : readings.AsReadOnly();
                FirstExcess = first;
                MaximumGrams = maximum;
            }
        }

        // Stop IDs identify visits. Item IDs must be unique while on board.
        public static Result Evaluate(CargoFit.Feature? declared, long limitGrams,
            IReadOnlyList<(string Id, long Grams)> initial, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Blocked);

            Result Invalid() => new Result(fit, Outcome.InvalidData);
            if (limitGrams <= 0 || initial == null || stops == null ||
                stops.Count > (int.MaxValue - 1) / 2)
                return Invalid();

            var aboard = new Dictionary<string, long>(StringComparer.Ordinal);
            var visits = new HashSet<string>(StringComparer.Ordinal);
            var readings = new List<Reading>();
            Reading? first = null;
            long mass = 0, maximum = 0;

            bool Load(IReadOnlyList<(string Id, long Grams)> items)
            {
                foreach (var item in items)
                {
                    if (string.IsNullOrWhiteSpace(item.Id) || item.Grams <= 0 ||
                        item.Grams > long.MaxValue - mass || !aboard.TryAdd(item.Id, item.Grams))
                        return false;
                    mass += item.Grams;
                }
                return true;
            }

            void Record(string id, Phase stage)
            {
                var reading = new Reading(id, stage, mass);
                readings.Add(reading);
                maximum = Math.Max(maximum, mass);
                if (mass > limitGrams && !first.HasValue) first = reading;
            }

            if (!Load(initial)) return Invalid();
            Record(null, Phase.Start);
            foreach (var stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || !visits.Add(stop.Id) ||
                    stop.Unload == null || stop.Returns == null)
                    return Invalid();

                foreach (string id in stop.Unload)
                {
                    if (string.IsNullOrWhiteSpace(id) || !aboard.Remove(id, out long grams))
                        return Invalid();
                    mass -= grams;
                }
                Record(stop.Id, Phase.AfterUnload);
                if (!Load(stop.Returns)) return Invalid();
                Record(stop.Id, Phase.AfterReturns);
            }

            return new Result(fit, first.HasValue ? Outcome.OverLimit : Outcome.Feasible,
                readings, first, maximum);
        }
    }
}
