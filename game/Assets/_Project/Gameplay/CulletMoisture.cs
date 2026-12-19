using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CulletMoisture
    {
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long WetGrams;
            public readonly int MoisturePermille;

            public Batch(string id, long wetGrams, int moisturePermille)
            {
                Id = id;
                WetGrams = wetGrams;
                MoisturePermille = moisturePermille;
            }
        }

        public readonly struct Settlement
        {
            public readonly long DryGrams;
            public readonly long ShortfallGrams;

            internal Settlement(long dryGrams, long contractGrams)
            {
                DryGrams = dryGrams;
                ShortfallGrams = Math.Max(0L, contractGrams - dryGrams);
            }
        }

        public static (CargoFit.Verdict Status, Settlement? Result) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Batch> batches, long contractGrams)
        {
            var status = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (batches == null) throw new ArgumentNullException(nameof(batches));
            if (contractGrams < 0) throw new ArgumentOutOfRangeException(nameof(contractGrams));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            // Integer milligrams keep fractional grams exact even for a long.MaxValue batch.
            decimal dryMilligrams = 0m;
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id))
                    throw new ArgumentException("Batch IDs must be nonblank and unique.", nameof(batches));
                if (batch.WetGrams <= 0)
                    throw new ArgumentOutOfRangeException(nameof(batches), "Batch mass must be positive.");
                if (batch.MoisturePermille < 0 || batch.MoisturePermille > 1000)
                    throw new ArgumentOutOfRangeException(nameof(batches), "Moisture must be in [0, 1000].");

                dryMilligrams += (decimal)batch.WetGrams * (1000 - batch.MoisturePermille);
            }

            long dryGrams = checked((long)(dryMilligrams / 1000m));
            return (status, new Settlement(dryGrams, contractGrams));
        }
    }
}
