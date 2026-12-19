using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyHaulZone
    {
        public enum Outcome { NoResult, InvalidData, Infeasible, Selected }

        // Closed interval in tenths of a degree Celsius. IDs identify the unit or a batch.
        public readonly struct Band
        {
            public readonly string Id;
            public readonly int MinTenths;
            public readonly int MaxTenths;

            public Band(string id, int minTenths, int maxTenths)
            {
                Id = id;
                MinTenths = minTenths;
                MaxTenths = maxTenths;
            }
        }

        public sealed class Result
        {
            public Outcome Status { get; }
            public int? SetpointTenths { get; }
            public int? CommonMinTenths { get; }
            public int? CommonMaxTenths { get; }
            public string LowerId { get; }
            public string UpperId { get; }

            internal Result(Outcome status, int? setpoint = null, int? commonMin = null,
                int? commonMax = null, string lowerId = null, string upperId = null)
            {
                Status = status;
                SetpointTenths = setpoint;
                CommonMinTenths = commonMin;
                CommonMaxTenths = commonMax;
                LowerId = lowerId;
                UpperId = upperId;
            }
        }

        // Current is a reference in tenths of °C and need not lie inside the new band.
        // A shared endpoint is a valid closed intersection. Ties on a bound use ordinal ID.
        public static (CargoFit.Verdict Fit, Result Output) Choose(
            CargoFit.Feature? declared, int currentTenths, Band unit, IReadOnlyList<Band> batches)
        {
            var fit = CargoFit.Check(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            if (!Valid(unit) || batches == null || batches.Count == 0)
                return (fit, new Result(Outcome.InvalidData));

            var ids = new HashSet<string>(StringComparer.Ordinal) { unit.Id };
            var lower = unit;
            var upper = unit;
            for (int i = 0; i < batches.Count; i++)
            {
                var batch = batches[i];
                if (!Valid(batch) || !ids.Add(batch.Id))
                    return (fit, new Result(Outcome.InvalidData));

                if (batch.MinTenths > lower.MinTenths ||
                    (batch.MinTenths == lower.MinTenths &&
                     string.CompareOrdinal(batch.Id, lower.Id) < 0))
                    lower = batch;
                if (batch.MaxTenths < upper.MaxTenths ||
                    (batch.MaxTenths == upper.MaxTenths &&
                     string.CompareOrdinal(batch.Id, upper.Id) < 0))
                    upper = batch;
            }

            if (lower.MinTenths > upper.MaxTenths)
                return (fit, new Result(Outcome.Infeasible, null,
                    lower.MinTenths, upper.MaxTenths, lower.Id, upper.Id));

            // Clamp without subtracting, so opposite Int32 extremes stay defined.
            int nearest = Math.Max(lower.MinTenths, Math.Min(currentTenths, upper.MaxTenths));
            return (fit, new Result(Outcome.Selected, nearest,
                lower.MinTenths, upper.MaxTenths, lower.Id, upper.Id));
        }

        private static bool Valid(Band band) =>
            !string.IsNullOrWhiteSpace(band.Id) && band.MinTenths <= band.MaxTenths;
    }
}
