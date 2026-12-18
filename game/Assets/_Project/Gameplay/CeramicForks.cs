using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CeramicForks
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NoEntry, Overweight, Fits }

        public readonly struct Threshold
        {
            public readonly string Id;
            public readonly long MaxCenterMm;
            public readonly long CapacityGrams;

            public Threshold(string id, long maxCenterMm, long capacityGrams)
            {
                Id = id;
                MaxCenterMm = maxCenterMm;
                CapacityGrams = capacityGrams;
            }
        }

        public static (Outcome Status, Threshold? Selected) Check(
            CargoFit.Feature? declared, long centerMm, long grossGrams,
            IReadOnlyList<Threshold> table)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null);
            if (centerMm < 0 || grossGrams <= 0 || table == null)
                return (Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Threshold? best = null;
            foreach (var row in table)
            {
                if (string.IsNullOrWhiteSpace(row.Id) || !ids.Add(row.Id) ||
                    row.MaxCenterMm <= 0 || row.CapacityGrams <= 0)
                    return (Outcome.InvalidData, null);

                // Compare directly so even the largest distances need no arithmetic.
                if (row.MaxCenterMm < centerMm) continue;
                if (!best.HasValue || row.MaxCenterMm < best.Value.MaxCenterMm ||
                    (row.MaxCenterMm == best.Value.MaxCenterMm &&
                     string.CompareOrdinal(row.Id, best.Value.Id) < 0))
                    best = row;
            }

            if (!best.HasValue) return (Outcome.NoEntry, null);
            return (grossGrams <= best.Value.CapacityGrams ? Outcome.Fits : Outcome.Overweight, best);
        }
    }
}
