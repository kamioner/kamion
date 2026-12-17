using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairySetpoint
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Conflict, Success }

        // Closed interval in tenths of a degree Celsius. IDs identify constraint sources.
        public readonly struct TemperatureRange
        {
            public readonly string Id;
            public readonly int Min;
            public readonly int Max;

            public TemperatureRange(string id, int min, int max)
            {
                Id = id;
                Min = min;
                Max = max;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) && Min <= Max;
        }

        // Lower.Min and Upper.Max define the intersection or explain the conflict.
        public static (Status Outcome, int? Setpoint, TemperatureRange? Lower, TemperatureRange? Upper)
            Check(CargoFit.Feature? declared, int current, TemperatureRange unit,
                IReadOnlyList<TemperatureRange> products)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.Incompatible, null, null, null);

            if (!unit.Valid || products == null || products.Count == 0)
                return (Status.InvalidInput, null, null, null);

            var lower = unit;
            var upper = unit;
            var ids = new HashSet<string>(StringComparer.Ordinal) { unit.Id };
            for (int i = 0; i < products.Count; i++)
            {
                var product = products[i];
                if (!product.Valid || !ids.Add(product.Id))
                    return (Status.InvalidInput, null, null, null);

                if (product.Min > lower.Min ||
                    (product.Min == lower.Min && string.CompareOrdinal(product.Id, lower.Id) < 0))
                    lower = product;
                if (product.Max < upper.Max ||
                    (product.Max == upper.Max && string.CompareOrdinal(product.Id, upper.Id) < 0))
                    upper = product;
            }

            if (lower.Min > upper.Max)
                return (Status.Conflict, null, lower, upper);

            // No subtraction, even when current and a limit are opposite Int32 extremes.
            int nearest = Math.Max(lower.Min, Math.Min(current, upper.Max));
            return (Status.Success, nearest, lower, upper);
        }
    }
}
