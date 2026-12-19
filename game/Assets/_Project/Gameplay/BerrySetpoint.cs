using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerrySetpoint
    {
        public enum Outcome { InvalidData, Infeasible, Selected }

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

        // All temperatures are tenths of a degree Celsius. Current is a reference,
        // so it need not lie on the grid or inside the new equipment range.
        public static (CargoFit.Verdict Fit, Outcome? Status, int? SetpointTenths) Select(
            CargoFit.Feature? declared, int minTenths, int maxTenths, int stepTenths,
            int currentTenths, IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (minTenths > maxTenths || stepTenths <= 0 || batches == null || batches.Count == 0)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long low = minTenths, high = maxTenths;
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    batch.MinTenths > batch.MaxTenths)
                    return (fit, Outcome.InvalidData, null);

                low = Math.Max(low, batch.MinTenths);
                high = Math.Min(high, batch.MaxTenths);
            }
            if (low > high) return (fit, Outcome.Infeasible, null);

            // Nonnegative offsets keep integer division valid even below zero.
            long first = (low - minTenths + stepTenths - 1) / stepTenths;
            long last = (high - minTenths) / stepTenths;
            if (first > last) return (fit, Outcome.Infeasible, null);

            long offset = Math.Max(0L, (long)currentTenths - minTenths);
            long nearest = offset / stepTenths;
            if (2 * (offset % stepTenths) > stepTenths) nearest++;
            long index = Math.Max(first, Math.Min(last, nearest));
            return (fit, Outcome.Selected, checked((int)(minTenths + index * stepTenths)));
        }
    }
}
