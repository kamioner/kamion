using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class FlaxOilYield
    {
        public readonly struct Portion
        {
            public readonly string VarietyId;
            public readonly long Grams;

            public Portion(string varietyId, long grams)
            {
                VarietyId = varietyId;
                Grams = grams;
            }
        }

        public readonly struct Rate
        {
            public readonly string VarietyId;
            public readonly int MlPerKg;

            public Rate(string varietyId, int mlPerKg)
            {
                VarietyId = varietyId;
                MlPerKg = mlPerKg;
            }
        }

        public sealed class Result
        {
            public IReadOnlyDictionary<string, long> MlByVariety { get; }
            public long TotalMl { get; }

            internal Result(SortedDictionary<string, long> volumes, long totalMl)
            {
                MlByVariety = new ReadOnlyDictionary<string, long>(volumes);
                TotalMl = totalMl;
            }
        }

        // A blocked trip has no output. For a compatible trip, missing rates
        // and malformed inputs are data errors, never partial yields.
        public static (CargoFit.Verdict Status, Result Output) Calculate(
            CargoFit.Feature? declared, IEnumerable<Portion> portions, IEnumerable<Rate> rates)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (portions == null) throw new ArgumentNullException(nameof(portions));
            if (rates == null) throw new ArgumentNullException(nameof(rates));

            var yields = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var rate in rates)
            {
                ValidateId(rate.VarietyId, nameof(rates));
                if (rate.MlPerKg <= 0) throw new ArgumentOutOfRangeException(nameof(rates));
                yields.Add(rate.VarietyId, rate.MlPerKg);
            }

            var grams = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var portion in portions)
            {
                ValidateId(portion.VarietyId, nameof(portions));
                if (portion.Grams <= 0) throw new ArgumentOutOfRangeException(nameof(portions));
                grams.TryGetValue(portion.VarietyId, out long previous);
                grams[portion.VarietyId] = checked(previous + portion.Grams);
            }

            var volumes = new SortedDictionary<string, long>(StringComparer.Ordinal);
            long total = 0;
            foreach (var entry in grams)
            {
                if (!yields.TryGetValue(entry.Key, out int rate))
                    throw new ArgumentException("Missing rate for " + entry.Key, nameof(rates));

                // Decimal holds the exact long × int product even when it exceeds Int64.
                long ml = (long)decimal.Floor((decimal)entry.Value * rate / 1000m);
                volumes.Add(entry.Key, ml);
                total = checked(total + ml);
            }
            return (status, new Result(volumes, total));
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank, trimmed variety ID.", parameter);
        }
    }
}
