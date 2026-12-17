using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Closed temperature bands for batches sharing one compartment, in tenths of °C.</summary>
    public static class ChillBandIntersection
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Conflict, Compatible }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly int MinTenths, MaxTenths;

            public Batch(string id, int minTenths, int maxTenths)
            {
                Id = id;
                MinTenths = minTenths;
                MaxTenths = maxTenths;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly (int MinTenths, int MaxTenths)? CommonBand;
            // All ties in ordinal order, populated only for a conflict.
            public readonly IReadOnlyList<string> HighestMinIds, LowestMaxIds;

            internal Result(Status state, (int, int)? band = null,
                IReadOnlyList<string> highestMinIds = null, IReadOnlyList<string> lowestMaxIds = null)
            {
                State = state;
                CommonBand = band;
                HighestMinIds = highestMinIds ?? Array.Empty<string>();
                LowestMaxIds = lowestMaxIds ?? Array.Empty<string>();
            }
        }

        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(Status.Unknown);
            if (batches == null || batches.Count == 0)
                return new Result(Status.InvalidInput);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            int lower = int.MinValue, upper = int.MaxValue;
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    batch.MinTenths > batch.MaxTenths)
                    return new Result(Status.InvalidInput);

                lower = Math.Max(lower, batch.MinTenths);
                upper = Math.Min(upper, batch.MaxTenths);
            }

            if (lower <= upper)
                return new Result(Status.Compatible, (lower, upper));

            var highestMin = new List<string>();
            var lowestMax = new List<string>();
            foreach (var batch in batches)
            {
                if (batch.MinTenths == lower) highestMin.Add(batch.Id);
                if (batch.MaxTenths == upper) lowestMax.Add(batch.Id);
            }
            highestMin.Sort(StringComparer.Ordinal);
            lowestMax.Sort(StringComparer.Ordinal);
            return new Result(Status.Conflict, null, highestMin.AsReadOnly(), lowestMax.AsReadOnly());
        }
    }
}
