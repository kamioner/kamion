using System;
using System.Collections.Generic;
using System.Numerics;

namespace Game.Gameplay
{
    public static class CulletPremium
    {
        private const int GramsPerTonne = 1_000_000;
        private const int MaxPpm = 1_000_000;

        public readonly struct Threshold
        {
            public readonly string Id;
            public readonly int MaxContaminationPpm;
            public readonly long GroszePerTonne;

            public Threshold(string id, int maxContaminationPpm, long groszePerTonne)
            {
                Id = id;
                MaxContaminationPpm = maxContaminationPpm;
                GroszePerTonne = groszePerTonne;
            }
        }

        public readonly struct Award
        {
            public readonly string ThresholdId;
            public readonly long Grosze;

            internal Award(string thresholdId, long grosze)
            {
                ThresholdId = thresholdId;
                Grosze = grosze;
            }
        }

        // A missing award means cargo fit blocked evaluation. A null threshold ID
        // inside an award means the load qualified for no premium.
        public static (CargoFit.Verdict Status, Award? Result) Calculate(
            CargoFit.Feature? declared, long massGrams, int contaminationPpm,
            IReadOnlyList<Threshold> thresholds)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (massGrams <= 0)
                throw new ArgumentOutOfRangeException(nameof(massGrams));
            if (contaminationPpm < 0 || contaminationPpm > MaxPpm)
                throw new ArgumentOutOfRangeException(nameof(contaminationPpm));
            if (thresholds == null)
                throw new ArgumentNullException(nameof(thresholds));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Threshold? best = null;
            foreach (var tier in thresholds)
            {
                if (string.IsNullOrWhiteSpace(tier.Id) || !ids.Add(tier.Id))
                    throw new ArgumentException("Expected unique nonblank threshold IDs.", nameof(thresholds));
                if (tier.MaxContaminationPpm < 0 || tier.MaxContaminationPpm > MaxPpm ||
                    tier.GroszePerTonne < 0)
                    throw new ArgumentOutOfRangeException(nameof(thresholds));

                if (contaminationPpm > tier.MaxContaminationPpm)
                    continue;
                if (!best.HasValue || tier.MaxContaminationPpm < best.Value.MaxContaminationPpm ||
                    (tier.MaxContaminationPpm == best.Value.MaxContaminationPpm &&
                     string.CompareOrdinal(tier.Id, best.Value.Id) < 0))
                    best = tier;
            }

            if (!best.HasValue)
                return (fit.Status, new Award(null, 0));

            // Only the final amount must fit in Int64. Integer division floors nonnegative values.
            var grosze = (BigInteger)massGrams * best.Value.GroszePerTonne / GramsPerTonne;
            return (fit.Status, new Award(best.Value.Id, (long)grosze));
        }
    }
}
