using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CandleCart
    {
        public readonly struct Carton
        {
            public readonly string Id;
            public readonly long Grams;

            public Carton(string id, long grams)
            {
                Id = id;
                Grams = grams;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, Overweight, Planned }

        public sealed class Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Outcome Status;
            public readonly IReadOnlyList<IReadOnlyList<string>> Trips;
            public readonly long? WalkingMeters;

            internal Result(CargoFit.Verdict verdict, Outcome status,
                IReadOnlyList<IReadOnlyList<string>> trips = null, long? walkingMeters = null)
            {
                Verdict = verdict;
                Status = status;
                Trips = trips;
                WalkingMeters = walkingMeters;
            }
        }

        // Each scan defines one physical carton occupying one slot.
        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Carton> scans,
            long maxGrams, int slots, long oneWayMeters)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.NotEvaluated);
            if (scans == null || maxGrams <= 0 || slots <= 0 || oneWayMeters < 0)
                return new Result(verdict, Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool overweight = false;
            foreach (var carton in scans)
            {
                if (string.IsNullOrWhiteSpace(carton.Id) || !ids.Add(carton.Id) || carton.Grams <= 0)
                    return new Result(verdict, Outcome.InvalidData);
                overweight |= carton.Grams > maxGrams;
            }
            if (overweight)
                return new Result(verdict, Outcome.Overweight);

            var trips = new List<IReadOnlyList<string>>();
            var load = new List<string>();
            long remaining = maxGrams;
            foreach (var carton in scans)
            {
                if (load.Count == slots || carton.Grams > remaining)
                {
                    trips.Add(load.AsReadOnly());
                    load = new List<string>();
                    remaining = maxGrams;
                }
                load.Add(carton.Id);
                remaining -= carton.Grams;
            }
            if (load.Count > 0)
                trips.Add(load.AsReadOnly());

            long legs = trips.Count == 0 ? 0 : 2L * trips.Count - 1;
            if (legs > 0 && oneWayMeters > long.MaxValue / legs)
                return new Result(verdict, Outcome.InvalidData);

            return new Result(verdict, Outcome.Planned, trips.AsReadOnly(), legs * oneWayMeters);
        }
    }
}
